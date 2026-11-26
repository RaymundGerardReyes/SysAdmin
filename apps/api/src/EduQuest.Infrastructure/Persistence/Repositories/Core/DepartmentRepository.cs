using System.Text;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Core.Departments;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Core;

public sealed class DepartmentRepository(EduQuestDbContext dbContext) : IDepartmentRepository
{
    public Task<Department?> GetByIdAsync(Guid id, CancellationToken ct) =>
        dbContext.Departments.FirstOrDefaultAsync(d => d.Id == id, ct);

    public Task<bool> ExistsByBusinessIdAsync(DepartmentBusinessId businessId, CancellationToken ct) =>
        dbContext.Departments.AsNoTracking().AnyAsync(d => d.BusinessId == businessId, ct);

    public async Task<DepartmentDto?> GetDetailByIdAsync(Guid id, CancellationToken ct) =>
        await (
            from d in dbContext.Departments.AsNoTracking()
            join head in dbContext.Employees.AsNoTracking() on d.HeadEmployeeId equals head.Id into heads
            from head in heads.DefaultIfEmpty()
            where d.Id == id
            select new DepartmentDto(
                d.Id,
                d.BusinessId.Value,
                d.Name,
                d.Description,
                d.Status.ToString(),
                d.ParentDepartmentId,
                d.HeadEmployeeId,
                head != null ? head.Name.DerivedFullName : null,
                d.RowVersion))
            .FirstOrDefaultAsync(ct);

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

        if (TryDecodeCursor(cursor, out var cursorName, out var cursorId))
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
            select new DepartmentDto(
                d.Id,
                d.BusinessId.Value,
                d.Name,
                d.Description,
                d.Status.ToString(),
                d.ParentDepartmentId,
                d.HeadEmployeeId,
                head != null ? head.Name.DerivedFullName : null,
                d.RowVersion))
            .Take(limit + 1)
            .ToListAsync(ct);

        var hasMore = rows.Count > limit;
        var items = hasMore ? rows.Take(limit).ToArray() : rows.ToArray();
        var nextCursor = hasMore && items.Length > 0
            ? EncodeCursor(items[^1].Name, items[^1].Id)
            : null;

        return new CursorPage<DepartmentDto>(items, nextCursor, hasMore);
    }

    public Task AddAsync(Department department, CancellationToken ct) =>
        dbContext.Departments.AddAsync(department, ct).AsTask();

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
        catch { }

        return false;
    }
}
