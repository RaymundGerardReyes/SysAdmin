using System.Text;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Services;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Access;

public sealed class ServiceRepository(EduQuestDbContext dbContext) : IServiceRepository
{
    public Task<Service?> GetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.Services.FirstOrDefaultAsync(s => s.Id == id, ct);

    public async Task<ServiceDto?> GetDtoByIdAsync(Guid id, CancellationToken ct)
    {
        var s = await dbContext.Services.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (s is null) return null;

        var names = await ActorDisplayNameResolver.ResolveAsync(dbContext, [s.CreatedByActorId], ct);
        return ToDto(s, names);
    }

    public async Task<ServiceBusinessId> NextBusinessIdAsync(CancellationToken ct)
    {
        var seq = await dbContext.Database
            .SqlQueryRaw<long>("SELECT nextval('access.service_business_id_seq') AS \"Value\"")
            .SingleAsync(ct);
        return ServiceBusinessId.FromSequence(seq);
    }

    public Task<bool> ExistsByBusinessIdAsync(ServiceBusinessId businessId, CancellationToken ct) =>
        dbContext.Services.AsNoTracking().AnyAsync(s => s.BusinessId == businessId, ct);

    public async Task<CursorPage<ServiceDto>> ListAsync(
        ServiceStatus? status,
        string? searchTerm,
        string? cursor,
        int limit,
        CancellationToken ct)
    {
        var query = dbContext.Services.AsNoTracking().AsQueryable();

        if (status.HasValue)
            query = query.Where(s => s.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(s =>
                EF.Functions.ILike(s.Name, pattern) ||
                EF.Functions.ILike(s.Category, pattern));
        }

        if (TryDecodeCursor(cursor, out var cursorName, out var cursorId))
        {
            query = query.Where(s =>
                string.Compare(s.Name, cursorName) > 0 ||
                (s.Name == cursorName && s.Id.CompareTo(cursorId) > 0));
        }

        var rows = await query
            .OrderBy(s => s.Name)
            .ThenBy(s => s.Id)
            .Take(limit + 1)
            .ToListAsync(ct);

        var hasMore = rows.Count > limit;
        var pageEntities = hasMore ? rows.Take(limit).ToArray() : rows.ToArray();
        var names = await ActorDisplayNameResolver.ResolveAsync(
            dbContext,
            pageEntities.Select(s => s.CreatedByActorId),
            ct);
        var items = pageEntities.Select(s => ToDto(s, names)).ToArray();

        var nextCursor = hasMore && items.Length > 0
            ? EncodeCursor(items[^1].Name, items[^1].Id)
            : null;

        return new CursorPage<ServiceDto>(items, nextCursor, hasMore);
    }

    public Task AddAsync(Service service, CancellationToken ct) =>
        dbContext.Services.AddAsync(service, ct).AsTask();

    private static ServiceDto ToDto(Service s, IReadOnlyDictionary<string, string> actorNames) =>
        new(
            s.Id,
            s.BusinessId.Value,
            s.Name,
            s.Category,
            s.ProviderVendor,
            s.PortalUrl,
            s.Status.ToString(),
            s.Notes,
            s.RowVersion,
            s.CreatedByActorId,
            ActorDisplayNameResolver.Lookup(actorNames, s.CreatedByActorId),
            s.CreatedAtUtc);

    private static string EncodeCursor(string name, Guid id) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes($"{name}|{id:N}"))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool TryDecodeCursor(string? cursor, out string name, out Guid id)
    {
        name = string.Empty;
        id = default;
        if (string.IsNullOrWhiteSpace(cursor)) return false;

        try
        {
            var padded = cursor.Replace('-', '+').Replace('_', '/');
            padded = (padded.Length % 4) switch { 2 => padded + "==", 3 => padded + "=", _ => padded };
            var parts = Encoding.UTF8.GetString(Convert.FromBase64String(padded)).Split('|');
            if (parts.Length == 2 && Guid.TryParse(parts[1], out id))
            {
                name = parts[0];
                return true;
            }
        }
        catch
        {
        }

        return false;
    }
}
