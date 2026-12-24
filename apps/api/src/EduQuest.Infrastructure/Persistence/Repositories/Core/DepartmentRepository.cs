using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Core.Departments;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Core;

public sealed class DepartmentRepository(EduQuestDbContext dbContext) : IDepartmentRepository
{
    public Task<Department?> GetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, ct);

    public async Task<DepartmentBusinessId> NextBusinessIdAsync(CancellationToken ct)
    {
        var seq = await dbContext.Database
            .SqlQueryRaw<long>("SELECT nextval('core.department_business_id_seq') AS \"Value\"")
            .SingleAsync(ct);
        return DepartmentBusinessId.FromSequence(seq);
    }

    public Task<bool> ExistsByBusinessIdAsync(DepartmentBusinessId businessId, CancellationToken ct) =>
        dbContext.Departments.AsNoTracking().AnyAsync(d => d.BusinessId == businessId, ct);

    public async Task<DepartmentDto?> GetDetailByIdAsync(Guid id, CancellationToken ct)
    {
        var row = await (
            from d in dbContext.Departments.AsNoTracking()
            join head in dbContext.Employees.AsNoTracking() on d.HeadEmployeeId equals head.Id into heads
            from head in heads.DefaultIfEmpty()
            where d.Id == id
            select new
            {
                Department = d,
                HeadName = head != null ? head.Name.DerivedFullName : null
            })
            .FirstOrDefaultAsync(ct);

        if (row is null) return null;

        var names = await ActorDisplayNameResolver.ResolveAsync(dbContext, [row.Department.CreatedByActorId], ct);
        return ToDto(row.Department, row.HeadName, names);
    }

    public async Task<CursorPage<DepartmentDto>> ListAsync(
        DepartmentStatus? status,
        string? searchTerm,
        string? cursor,
        int limit,
        CancellationToken ct)
    {
        var query = dbContext.Departments.AsNoTracking().AsQueryable();

        if (status.HasValue)
            query = query.Where(d => d.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var pattern = $"%{searchTerm.Trim()}%";
            query = query.Where(d => EF.Functions.ILike(d.Name, pattern));
        }

        if (KeysetCursorCodec.TryDecodeStringKey(cursor, out var cursorName, out var cursorId))
        {
            query = query.Where(d =>
                string.Compare(d.Name, cursorName) > 0 ||
                (d.Name == cursorName && d.Id.CompareTo(cursorId) > 0));
        }

        var rows = await (
            from d in query
            join head in dbContext.Employees.AsNoTracking() on d.HeadEmployeeId equals head.Id into heads
            from head in heads.DefaultIfEmpty()
            orderby d.Name, d.Id
            select new
            {
                Department = d,
                HeadName = head != null ? head.Name.DerivedFullName : null
            })
            .Take(limit + 1)
            .ToListAsync(ct);

        var hasMore = rows.Count > limit;
        var pageRows = hasMore ? rows.Take(limit).ToArray() : rows.ToArray();
        var names = await ActorDisplayNameResolver.ResolveAsync(
            dbContext,
            pageRows.Select(r => r.Department.CreatedByActorId),
            ct);
        var items = pageRows.Select(r => ToDto(r.Department, r.HeadName, names)).ToArray();

        var nextCursor = hasMore && items.Length > 0
            ? KeysetCursorCodec.EncodeStringKey(items[^1].Name, items[^1].Id)
            : null;

        return new CursorPage<DepartmentDto>(items, nextCursor, hasMore);
    }

    public Task AddAsync(Department department, CancellationToken ct) =>
        dbContext.Departments.AddAsync(department, ct).AsTask();

    private static DepartmentDto ToDto(
        Department d,
        string? headName,
        IReadOnlyDictionary<string, string> actorNames) =>
        new(
            d.Id,
            d.BusinessId.Value,
            d.Name,
            d.Description,
            d.Status.ToString(),
            d.ParentDepartmentId,
            d.HeadEmployeeId,
            headName,
            d.RowVersion,
            d.CreatedByActorId,
            ActorDisplayNameResolver.Lookup(actorNames, d.CreatedByActorId),
            d.CreatedAtUtc);
}
