using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Access;

// 1. GetServiceById
public sealed record GetServiceByIdQuery(Guid ServiceId) : IQuery<ServiceDto>
{
    public string QueryName => "Access.GetServiceById";
    public string? TargetEntityType => nameof(Service);
    public string? TargetEntityId => ServiceId.ToString();
}

public sealed class GetServiceByIdValidator : AbstractValidator<GetServiceByIdQuery>
{
    public GetServiceByIdValidator()
    {
        RuleFor(x => x.ServiceId).NotEmpty();
    }
}

public sealed class GetServiceByIdHandler(IServiceRepository serviceRepository)
    : IQueryHandler<GetServiceByIdQuery, ServiceDto>
{
    public async Task<Result<ServiceDto>> HandleAsync(GetServiceByIdQuery query, CancellationToken ct)
    {
        var service = await serviceRepository.GetByIdAsync(query.ServiceId, ct);
        if (service is null)
        {
            return Error.NotFound("SERVICE_NOT_FOUND", "Service was not found.");
        }

        return new ServiceDto(
            service.Id,
            service.BusinessId.Value,
            service.Name,
            service.Category,
            service.ProviderVendor,
            service.PortalUrl,
            service.Status.ToString(),
            service.Notes,
            service.RowVersion);
    }
}

// 2. UpdateService
public sealed record UpdateServiceCommand(
    Guid ServiceId,
    string Name,
    string Category,
    string? ProviderVendor,
    string? PortalUrl,
    ServiceStatus Status,
    string? Notes,
    long ExpectedRowVersion,
    string IdempotencyKey) : IControlledCommand<ServiceUpdatedDto>
{
    public string CommandName => "Access.UpdateService";
    public string? TargetEntityType => nameof(Service);
    public string? TargetEntityId => ServiceId.ToString();
}

public sealed record ServiceUpdatedDto(Guid Id, string Name, string Status, long RowVersion);

public sealed class UpdateServiceValidator : AbstractValidator<UpdateServiceCommand>
{
    public UpdateServiceValidator()
    {
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ProviderVendor).MaximumLength(120);
        RuleFor(x => x.PortalUrl).MaximumLength(500);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateServiceHandler(IServiceRepository serviceRepository)
    : IControlledCommandHandler<UpdateServiceCommand, ServiceUpdatedDto>
{
    public async Task<Result<ServiceUpdatedDto>> HandleAsync(UpdateServiceCommand command, CancellationToken ct)
    {
        var service = await serviceRepository.GetByIdAsync(command.ServiceId, ct);
        if (service is null)
        {
            return Error.NotFound("SERVICE_NOT_FOUND", "Service was not found.");
        }

        if (service.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Service was modified by another actor. Reload and retry.");
        }

        var prevName = service.Name;
        var prevCategory = service.Category;
        var prevVendor = service.ProviderVendor;
        var prevPortalUrl = service.PortalUrl;
        var prevStatus = service.Status;
        var prevNotes = service.Notes;

        service.UpdateDetails(
            command.Name,
            command.Category,
            command.ProviderVendor,
            command.PortalUrl,
            command.Status,
            command.Notes);

        var hasChanges =
            !string.Equals(prevName, service.Name, StringComparison.Ordinal) ||
            !string.Equals(prevCategory, service.Category, StringComparison.Ordinal) ||
            !string.Equals(prevVendor, service.ProviderVendor, StringComparison.Ordinal) ||
            !string.Equals(prevPortalUrl, service.PortalUrl, StringComparison.Ordinal) ||
            prevStatus != service.Status ||
            !string.Equals(prevNotes, service.Notes, StringComparison.Ordinal);

        return new ServiceUpdatedDto(
            service.Id,
            service.Name,
            service.Status.ToString(),
            hasChanges ? service.RowVersion + 1 : service.RowVersion);
    }
}

// 3. GetServiceAccountById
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

// 4. UpdateServiceAccount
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
