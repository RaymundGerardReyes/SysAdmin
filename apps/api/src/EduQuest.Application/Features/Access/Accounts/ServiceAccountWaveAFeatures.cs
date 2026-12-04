using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Access;

// 1. GetServiceAccountById
public sealed record GetServiceAccountByIdQuery(Guid ServiceAccountId) : IQuery<ServiceAccountDetailDto>
{
    public string QueryName => "Access.GetServiceAccountById";
    public string? TargetEntityType => nameof(ServiceAccount);
    public string? TargetEntityId => ServiceAccountId.ToString();
}

public sealed record ServiceAccountDetailDto(
    Guid Id,
    Guid ServiceId,
    string AccountIdentifier,
    string DisplayLabel,
    bool IsSharedAccount,
    string? CredentialVaultRef,
    string ExternalStatus,
    string VerificationStatus,
    long RowVersion);

public sealed class GetServiceAccountByIdValidator : AbstractValidator<GetServiceAccountByIdQuery>
{
    public GetServiceAccountByIdValidator()
    {
        RuleFor(x => x.ServiceAccountId).NotEmpty();
    }
}

public sealed class GetServiceAccountByIdHandler(IServiceAccountRepository serviceAccountRepository)
    : IQueryHandler<GetServiceAccountByIdQuery, ServiceAccountDetailDto>
{
    public async Task<Result<ServiceAccountDetailDto>> HandleAsync(
        GetServiceAccountByIdQuery query,
        CancellationToken ct)
    {
        var account = await serviceAccountRepository.GetByIdAsync(query.ServiceAccountId, ct);
        if (account is null)
        {
            return Error.NotFound("SERVICE_ACCOUNT_NOT_FOUND", "Service account was not found.");
        }

        return new ServiceAccountDetailDto(
            account.Id,
            account.ServiceId,
            account.AccountIdentifier.Value,
            account.DisplayLabel,
            account.IsSharedAccount,
            account.CredentialVaultRef?.ReferenceUri,
            account.ExternalStatus.ToString(),
            account.VerificationStatus.ToString(),
            account.RowVersion);
    }
}

// 2. UpdateServiceAccount
public sealed record UpdateServiceAccountCommand(
    Guid ServiceAccountId,
    string DisplayLabel,
    string? CredentialVaultUri,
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
    string? CredentialVaultRef,
    long RowVersion);

public sealed class UpdateServiceAccountValidator : AbstractValidator<UpdateServiceAccountCommand>
{
    public UpdateServiceAccountValidator()
    {
        RuleFor(x => x.ServiceAccountId).NotEmpty();
        RuleFor(x => x.DisplayLabel).NotEmpty().MaximumLength(150);
        RuleFor(x => x.CredentialVaultUri)
            .MaximumLength(500)
            .Matches(@"^(dotenvx|vault|env)://[A-Z0-9_\-/.]{3,128}$")
            .When(x => !string.IsNullOrWhiteSpace(x.CredentialVaultUri))
            .WithMessage("Credential vault reference must use dotenvx://, vault://, or env://.");
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateServiceAccountHandler(IServiceAccountRepository serviceAccountRepository)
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

        CredentialVaultReference? vaultRef = string.IsNullOrWhiteSpace(command.CredentialVaultUri)
            ? null
            : CredentialVaultReference.Create(command.CredentialVaultUri);

        var prevDisplayLabel = account.DisplayLabel;
        var prevVaultUri = account.CredentialVaultRef?.ReferenceUri;

        account.UpdateDetails(command.DisplayLabel, vaultRef);

        var hasChanges =
            !string.Equals(prevDisplayLabel, account.DisplayLabel, StringComparison.Ordinal) ||
            !string.Equals(prevVaultUri, account.CredentialVaultRef?.ReferenceUri, StringComparison.Ordinal);

        return new ServiceAccountUpdatedDto(
            account.Id,
            account.DisplayLabel,
            account.CredentialVaultRef?.ReferenceUri,
            hasChanges ? account.RowVersion + 1 : account.RowVersion);
    }
}
