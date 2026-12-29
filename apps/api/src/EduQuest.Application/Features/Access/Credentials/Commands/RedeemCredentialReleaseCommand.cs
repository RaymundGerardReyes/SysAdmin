using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Common;
using FluentValidation;
using Microsoft.Extensions.Logging;

namespace EduQuest.Application.Features.Access.Credentials.Commands;

public sealed record RedeemCredentialReleaseCommand(
    Guid ReleaseId,
    string IdempotencyKey)
    : IControlledCommand<CredentialReleaseClaimedDto>
{
    public string CommandName => "Access.RedeemCredentialRelease";
    public string? TargetEntityType => nameof(CredentialRelease);
    public string? TargetEntityId => ReleaseId.ToString();
}

/// <summary>
/// Strictly non-secret DTO passed back through the command pipeline (IdempotencyBehavior & TransactionalAuditBehavior).
/// The plaintext secret is NEVER placed on this DTO; it is carried strictly in request-scoped memory via ICredentialRedemptionSecretBuffer.
/// </summary>
public sealed record CredentialReleaseClaimedDto(
    Guid ReleaseId,
    Guid AccessAssignmentId,
    Guid ServiceId,
    string ServiceName,
    Guid ServiceAccountId,
    string AccountIdentifier,
    string ServiceAccountDisplayLabel,
    string AccessRole,
    string RecipientEmployeeFullName,
    DateTimeOffset ConsumedAtUtc);

public sealed class RedeemCredentialReleaseValidator : AbstractValidator<RedeemCredentialReleaseCommand>
{
    public RedeemCredentialReleaseValidator()
    {
        RuleFor(x => x.ReleaseId).NotEmpty();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class RedeemCredentialReleaseHandler(
    ICredentialReleaseRepository releaseRepository,
    IApplicationUserRepository userRepository,
    IEmployeeRepository employeeRepository,
    IAccessAssignmentRepository assignmentRepository,
    IServiceAccountRepository accountRepository,
    IServiceRepository serviceRepository,
    IAccountPasswordVault passwordVault,
    ICredentialRedemptionSecretBuffer secretBuffer,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider,
    ILogger<RedeemCredentialReleaseHandler> logger)
    : IControlledCommandHandler<RedeemCredentialReleaseCommand, CredentialReleaseClaimedDto>
{
    public async Task<Result<CredentialReleaseClaimedDto>> HandleAsync(
        RedeemCredentialReleaseCommand command,
        CancellationToken ct)
    {
        // 1. Verify authenticated actor and resolve linked ApplicationUser -> EmployeeId
        if (!actorContext.IsAuthenticated)
        {
            return Error.Unauthorized("AUTHZ_UNAUTHENTICATED", "Authentication is required to redeem credentials.");
        }

        var actorUserId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
        if (!actorUserId.HasValue)
        {
            return Error.Unauthorized("AUTHZ_ACTOR_UNKNOWN", "Authenticated user session could not be verified.");
        }

        var appUser = await userRepository.GetByIdAsync(actorUserId.Value, ct);
        if (appUser is null || !appUser.LinkedEmployeeId.HasValue)
        {
            return Error.Forbidden(
                "CREDENTIAL_RELEASE_NO_LINKED_EMPLOYEE",
                "Your application account is not linked to an employee profile.");
        }

        var linkedEmployeeId = appUser.LinkedEmployeeId.Value;

        // 2. Load release (NoTracking so atomic ExecuteUpdateAsync owns the claim lock cleanly)
        var release = await releaseRepository.GetByIdNoTrackingAsync(command.ReleaseId, ct);
        if (release is null)
        {
            return Error.NotFound("CREDENTIAL_RELEASE_NOT_FOUND", "Credential release was not found.");
        }

        // 3. Recipient-bound authorization check (even admins cannot redeem another employee's release)
        if (release.RecipientEmployeeId != linkedEmployeeId)
        {
            return Error.Forbidden(
                "CREDENTIAL_RELEASE_RECIPIENT_MISMATCH",
                "Only the intended assigned employee may redeem this credential release.");
        }

        var utcNow = timeProvider.GetUtcNow();

        if (release.IsConsumed)
        {
            return Error.Conflict(
                "CREDENTIAL_RELEASE_ALREADY_CONSUMED",
                "This one-time credential release has already been redeemed.");
        }

        if (release.IsRevoked)
        {
            return Error.BusinessRule(
                "CREDENTIAL_RELEASE_REVOKED",
                "This credential release has been revoked.");
        }

        if (release.IsExpired(utcNow))
        {
            return Error.BusinessRule(
                "CREDENTIAL_RELEASE_EXPIRED",
                "This credential release has expired. Request a fresh release from an administrator.");
        }

        // 4. Live employee employment eligibility check
        var employee = await employeeRepository.GetByIdAsync(linkedEmployeeId, ct);
        if (employee is null || !employee.IsCurrentlyEmployed)
        {
            return Error.Forbidden(
                "EMPLOYEE_NOT_ELIGIBLE_FOR_CREDENTIAL",
                "Only currently employed active staff can redeem credentials.");
        }

        // 5. Live access assignment ownership & active status check
        var assignment = await assignmentRepository.GetByIdAsync(release.AccessAssignmentId, ct);
        if (assignment is null ||
            assignment.EmployeeId != linkedEmployeeId ||
            assignment.Status != EmployeeAccessStatus.Active)
        {
            return Error.Forbidden(
                "ACCESS_ASSIGNMENT_NOT_ACTIVE",
                "Your access assignment is no longer active.");
        }

        // 6. Live service account & service eligibility + vault pointer freshness check
        var account = await accountRepository.GetByIdAsync(release.ServiceAccountId, ct);
        if (account is null ||
            account.ExternalStatus is ExternalAccountStatus.Suspended or ExternalAccountStatus.Deactivated ||
            account.CredentialVaultRef is null ||
            !account.HasStoredPassword)
        {
            return Error.BusinessRule(
                "SERVICE_ACCOUNT_NOT_ELIGIBLE",
                "The target service account is no longer eligible for credential retrieval.");
        }

        if (!string.Equals(
                account.CredentialVaultRef.ReferenceUri,
                release.CredentialVaultReferenceSnapshot.ReferenceUri,
                StringComparison.Ordinal))
        {
            return Error.BusinessRule(
                "CREDENTIAL_RELEASE_VAULT_ROTATED",
                "The account password changed after this link was sent. Ask your administrator for a new link.");
        }

        var service = await serviceRepository.GetByIdAsync(account.ServiceId, ct);
        if (service is null)
        {
            return Error.NotFound("SERVICE_NOT_FOUND", "Parent service was not found.");
        }

        service.EnsureActiveForProvisioning("RedeemCredentialRelease");

        // 7. Atomic single-use claim in PostgreSQL BEFORE resolving secret
        var claimed = await releaseRepository.TryClaimForRedemptionAsync(
            release.Id,
            linkedEmployeeId,
            actorContext.ActorId,
            utcNow,
            ct);

        if (!claimed)
        {
            return Error.Conflict(
                "CREDENTIAL_RELEASE_ALREADY_CONSUMED",
                "This one-time credential release was already consumed, revoked, or expired.");
        }

        // 8. Resolve secret from vault AFTER atomic claim; returning an Error rolls back the surrounding transaction
        string resolvedSecret;
        try
        {
            resolvedSecret = await passwordVault.ReadAsync(
                account.Id,
                release.CredentialVaultReferenceSnapshot,
                ct);
        }
        catch (Exception ex)
        {
            logger.LogError(
                "Vault resolution failed during credential release {ReleaseId} ({ExceptionType}). Transaction will roll back so release remains safely retryable.",
                release.Id,
                ex.GetType().Name);
            return Error.Unexpected(
                "CREDENTIAL_VAULT_RESOLUTION_FAILED",
                "Unable to retrieve the credential from the password store. Your release was not consumed; please retry shortly or contact IT Operations.");
        }

        // 9. Hand secret to request-scoped memory buffer only (never serialized to DB/idempotency/audit)
        secretBuffer.Put(release.Id, resolvedSecret);

        return new CredentialReleaseClaimedDto(
            release.Id,
            assignment.Id,
            service.Id,
            service.Name,
            account.Id,
            account.AccountIdentifier.Value,
            account.DisplayLabel,
            assignment.AccessRole,
            employee.Name.DerivedFullName,
            utcNow);
    }
}
