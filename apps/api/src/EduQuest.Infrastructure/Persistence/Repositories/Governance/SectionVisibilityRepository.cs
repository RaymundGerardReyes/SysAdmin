using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Governance.SectionVisibility;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Repositories.Governance;

public sealed class SectionVisibilityRepository(EduQuestDbContext dbContext) : ISectionVisibilityRepository
{
    public async Task<IReadOnlyList<DocumentSectionVisibility>> GetByDocumentKeyAsync(
        string documentKey,
        CancellationToken ct) =>
        await dbContext.DocumentSectionVisibilities
            .Where(s => s.DocumentKey == documentKey)
            .OrderBy(s => s.SectionPath)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<DocumentSectionVisibility>> ListHiddenAsync(
        string? documentKey,
        CancellationToken ct)
    {
        var query = dbContext.DocumentSectionVisibilities
            .AsNoTracking()
            .Where(s => s.IsHidden);

        if (!string.IsNullOrWhiteSpace(documentKey))
        {
            var normalized = documentKey.Trim().ToLowerInvariant();
            query = query.Where(s => s.DocumentKey == normalized);
        }

        return await query
            .OrderBy(s => s.DocumentKey)
            .ThenBy(s => s.SectionPath)
            .ToListAsync(ct);
    }

    public Task AddRangeAsync(IEnumerable<DocumentSectionVisibility> sections, CancellationToken ct) =>
        dbContext.DocumentSectionVisibilities.AddRangeAsync(sections, ct);
}
