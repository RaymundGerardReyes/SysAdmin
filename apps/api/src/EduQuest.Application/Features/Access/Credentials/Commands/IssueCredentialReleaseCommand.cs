using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Access.Credentials.Commands;

public sealed class CredentialReleaseOptions
{
    public const string SectionName = "Security:CredentialRelease";
    public int DefaultTtlMinutes { get; set; } = 15;
    public int MaxTtlMinutes { get; set; } = 1440;
}

public sealed record IssueCredentialReleaseCommand(
    Guid AccessAssignmentId,
    int? ExpiresInMinutes,
    string? SecretVersionReference,
    string IdempotencyKey)
    : IControlledCommand<CredentialReleaseIssuedDto>
{
    public string CommandName => "Access.IssueCredentialRelease";
    public string? TargetEntityType => nameof(CredentialRelease);
    public string? TargetEntityId => AccessAssignmentId.ToString();
}

public sealed record CredentialReleaseIssuedDto(
    Guid ReleaseId,
    Guid AccessAssignmentId,
    Guid ServiceAccountId,
    Guid RecipientEmployeeId,
    string LifecycleStatus,
    DateTimeOffset ExpiresAtUtc,
    string PortalPath);

public sealed class IssueCredentialReleaseValidator : AbstractValidator<IssueCredentialReleaseCommand>
{
    public IssueCredentialReleaseValidator()
    {
        RuleFor(x => x.AccessAssignmentId).NotEmpty();
        RuleFor(x => x.ExpiresInMinutes)
            .InclusiveBetween(1, 1440)
            .When(x => x.ExpiresInMinutes.HasValue);
        RuleFor(x => x.SecretVersionReference)
            .MaximumLength(128)
            .When(x => !string.IsNullOrWhiteSpace(x.SecretVersionReference));
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class IssueCredentialReleaseHandler(
    IAccessAssignmentRepository assignmentRepository,
    IServiceAccountRepository accountRepository,
    IServiceRepository serviceRepository,
    IEmployeeRepository employeeRepository,
    ICredentialReleaseRepository releaseRepository,
    ICurrentActorContext actorContext,
    CredentialReleaseOptions options,
    TimeProvider timeProvider)
    : IControlledCommandHandler<IssueCredentialReleaseCommand, CredentialReleaseIssuedDto>
{
    public async Task<Result<CredentialReleaseIssuedDto>> HandleAsync(
        IssueCredentialReleaseCommand command,
        CancellationToken ct)
    {
        var assignment = await assignmentRepository.GetByIdAsync(command.AccessAssignmentId, ct);
        if (assignment is null)
        {
            return Error.NotFound("ACCESS_ASSIGNMENT_NOT_FOUND", "Access assignment was not found.");
        }

        if (assignment.Status != EmployeeAccessStatus.Active)
        {
            return Error.BusinessRule(
                "ACCESS_ASSIGNMENT_NOT_ACTIVE",
                $"Cannot issue a credential release because assignment status is '{assignment.Status}'.");
        }

        var account = await accountRepository.GetByIdAsync(assignment.ServiceAccountId, ct);
        if (account is null)
        {
            return Error.NotFound("SERVICE_ACCOUNT_NOT_FOUND", "Service account was not found.");
        }

        if (account.ExternalStatus is ExternalAccountStatus.Suspended or ExternalAccountStatus.Deactivated)
        {
            return Error.BusinessRule(
                "SERVICE_ACCOUNT_NOT_ACTIVE",
                $"Cannot issue credential release for account '{account.AccountIdentifier.Value}' with status '{account.ExternalStatus}'.");
        }

        if (account.CredentialVaultRef is null || !account.HasStoredPassword)
        {
            return Error.BusinessRule(
                "SERVICE_ACCOUNT_NO_VAULT_REFERENCE",
                $"Service account '{account.AccountIdentifier.Value}' has no saved password, so there is nothing to send. Add its password under the service's login accounts first.");
        }

        var service = await serviceRepository.GetByIdAsync(account.ServiceId, ct);
        if (service is null)
        {
            return Error.NotFound("SERVICE_NOT_FOUND", "Parent service was not found.");
        }

        service.EnsureActiveForProvisioning("IssueCredentialRelease");

        var employee = await employeeRepository.GetByIdAsync(assignment.EmployeeId, ct);
        if (employee is null)
        {
            return Error.NotFound("EMPLOYEE_NOT_FOUND", "Assigned employee was not found.");
        }

        if (!employee.IsCurrentlyEmployed)
        {
            return Error.BusinessRule(
                "EMPLOYEE_NOT_ELIGIBLE_FOR_CREDENTIAL",
                $"Employee '{employee.BusinessId.Value}' with status '{employee.Status}' is not eligible for credential distribution.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var cfg = options;
        var maxTtl = Math.Clamp(cfg.MaxTtlMinutes, 1, 1440);
        var defaultTtl = Math.Clamp(cfg.DefaultTtlMinutes, 1, maxTtl);
        var effectiveMinutes = Math.Clamp(command.ExpiresInMinutes ?? defaultTtl, 1, maxTtl);
        var expiresAtUtc = utcNow.AddMinutes(effectiveMinutes);

        var release = CredentialRelease.Issue(
            assignment.Id,
            account.Id,
            employee.Id,
            account.CredentialVaultRef,
            command.SecretVersionReference,
            actorContext.ActorId,
            expiresAtUtc,
            utcNow);

        await releaseRepository.AddAsync(release, ct);

        return new CredentialReleaseIssuedDto(
            release.Id,
            release.AccessAssignmentId,
            release.ServiceAccountId,
            release.RecipientEmployeeId,
            release.GetLifecycleStatus(utcNow),
            release.ExpiresAtUtc,
            $"/access/credential-releases/{release.Id}");
    }
}
