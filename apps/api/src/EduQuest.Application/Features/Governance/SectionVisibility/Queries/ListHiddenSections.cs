using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Governance.SectionVisibility.Queries;

public sealed record ListHiddenSectionsQuery(string? DocumentKey = null)
    : IQuery<IReadOnlyList<HiddenSectionDto>>
{
    public string QueryName => "Governance.ListHiddenSections";
    public string? TargetEntityType => "DocumentSectionVisibility";
}

public sealed record HiddenSectionDto(
    Guid Id,
    string DocumentKey,
    string SectionPath,
    string HeadingTitle,
    string? HiddenReason,
    string? HiddenByActorId,
    DateTimeOffset? HiddenAtUtc,
    long RowVersion);

public sealed class ListHiddenSectionsHandler(ISectionVisibilityRepository visibilityRepository)
    : IQueryHandler<ListHiddenSectionsQuery, IReadOnlyList<HiddenSectionDto>>
{
    public async Task<Result<IReadOnlyList<HiddenSectionDto>>> HandleAsync(
        ListHiddenSectionsQuery query,
        CancellationToken ct)
    {
        var items = await visibilityRepository.ListHiddenAsync(query.DocumentKey, ct);
        IReadOnlyList<HiddenSectionDto> dtos = items
            .Select(s => new HiddenSectionDto(
                s.Id,
                s.DocumentKey,
                s.SectionPath.Value,
                s.HeadingTitle,
                s.HiddenReason,
                s.HiddenByActorId,
                s.HiddenAtUtc,
                s.RowVersion))
            .ToArray();

        return Result<IReadOnlyList<HiddenSectionDto>>.Success(dtos);
    }
}
