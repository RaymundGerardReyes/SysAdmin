using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Migration.Sync.Queries.GetLoginRegistrySyncHealth;

public sealed class GetLoginRegistrySyncHealthHandler(ILoginRegistrySyncService syncService)
    : IQueryHandler<GetLoginRegistrySyncHealthQuery, LoginRegistrySyncHealthDto>
{
    public async Task<Result<LoginRegistrySyncHealthDto>> HandleAsync(
        GetLoginRegistrySyncHealthQuery query,
        CancellationToken ct) =>
        Result<LoginRegistrySyncHealthDto>.Success(await syncService.GetHealthAsync(ct));
}
