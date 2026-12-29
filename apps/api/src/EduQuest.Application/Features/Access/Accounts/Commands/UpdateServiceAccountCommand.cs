using System.Text.Json.Serialization;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Access;

public sealed record UpdateServiceAccountCommand(
    Guid ServiceAccountId,
    string DisplayLabel,
    [property: JsonIgnore] AccountPasswordInput? NewPassword,
    bool RemovePassword,
    long ExpectedRowVersion,
    string IdempotencyKey) : IControlledCommand<ServiceAccountUpdatedDto>
{
    public string CommandName => "Access.UpdateServiceAccount";
    public string? TargetEntityType => nameof(ServiceAccount);
    public string? TargetEntityId => ServiceAccountId.ToString();
}

public sealed record ServiceAccountUpdatedDto(
    Guid Id,
    string DisplayLabel,
    bool HasStoredPassword,
    long RowVersion);

public sealed class UpdateServiceAccountValidator : AbstractValidator<UpdateServiceAccountCommand>
{
    public UpdateServiceAccountValidator()
    {
        RuleFor(x => x.ServiceAccountId).NotEmpty();
        RuleFor(x => x.DisplayLabel).NotEmpty().MaximumLength(150);
        RuleFor(x => x.NewPassword!).SetValidator(new AccountPasswordInputValidator()).When(x => x.NewPassword is not null);
        RuleFor(x => x.RemovePassword).Equal(false)
            .When(x => x.NewPassword is not null)
            .WithMessage("Enter a new password or remove the saved one, not both.");
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateServiceAccountHandler(
    IServiceAccountRepository serviceAccountRepository,
    ICredentialReleaseRepository credentialReleaseRepository,
    IAccountPasswordVault passwordVault,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<UpdateServiceAccountCommand, ServiceAccountUpdatedDto>
{
    public async Task<Result<ServiceAccountUpdatedDto>> HandleAsync(
        UpdateServiceAccountCommand command,
        CancellationToken ct)
    {
        var account = await serviceAccountRepository.GetByIdAsync(command.ServiceAccountId, ct);
        if (account is null)
        {
            return Error.NotFound("SERVICE_ACCOUNT_NOT_FOUND", "Service account was not found.");
        }

        if (account.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict(
                "OPTIMISTIC_CONCURRENCY_CONFLICT",
                "Service account was modified by another actor. Reload and retry.");
        }

        var prevDisplayLabel = account.DisplayLabel;
        var prevVaultUri = account.CredentialVaultRef?.ReferenceUri;

        var vaultRef = account.CredentialVaultRef;
        if (command.NewPassword is not null)
        {
            vaultRef = await passwordVault.StoreAsync(account.Id, command.NewPassword.Value, ct);
        }
        else if (command.RemovePassword)
        {
            await passwordVault.RemoveAsync(account.Id, ct);
            vaultRef = null;
        }

        account.UpdateDetails(command.DisplayLabel, vaultRef);

        var vaultRefChanged = !string.Equals(prevVaultUri, account.CredentialVaultRef?.ReferenceUri, StringComparison.Ordinal);
        if (vaultRefChanged)
        {
            var utcNow = timeProvider.GetUtcNow();
            await credentialReleaseRepository.RevokePendingByServiceAccountAsync(
                account.Id,
                account.CredentialVaultRef?.ReferenceUri,
                "The account password was changed or removed.",
                actorContext.ActorId,
                utcNow,
                ct);
            account.RecordCredentialVaultRotation(prevVaultUri, actorContext.ActorId, utcNow);
        }

        var hasChanges =
            !string.Equals(prevDisplayLabel, account.DisplayLabel, StringComparison.Ordinal) ||
            !string.Equals(prevVaultUri, account.CredentialVaultRef?.ReferenceUri, StringComparison.Ordinal);

        return new ServiceAccountUpdatedDto(
            account.Id,
            account.DisplayLabel,
            account.HasStoredPassword,
            hasChanges ? account.RowVersion + 1 : account.RowVersion);
    }
}
