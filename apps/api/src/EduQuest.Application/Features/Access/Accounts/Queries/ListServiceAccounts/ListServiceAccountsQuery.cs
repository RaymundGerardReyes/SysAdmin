using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Accounts.Queries.ListServiceAccounts;

public sealed record ListServiceAccountsQuery(Guid? ServiceId)
    : IQuery<IReadOnlyList<ServiceAccountDto>>
{
    public string QueryName => "Access.ListServiceAccounts";
    public string? TargetEntityType => nameof(ServiceAccount);
    public string? TargetEntityId => ServiceId?.ToString();
}

public sealed class ListServiceAccountsHandler(IServiceAccountRepository accountRepository)
    : IQueryHandler<ListServiceAccountsQuery, IReadOnlyList<ServiceAccountDto>>
{
    public async Task<Result<IReadOnlyList<ServiceAccountDto>>> HandleAsync(
        ListServiceAccountsQuery query,
        CancellationToken ct) =>
        Result<IReadOnlyList<ServiceAccountDto>>.Success(
            await accountRepository.ListByServiceAsync(query.ServiceId, ct));
}
