using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Access;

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
