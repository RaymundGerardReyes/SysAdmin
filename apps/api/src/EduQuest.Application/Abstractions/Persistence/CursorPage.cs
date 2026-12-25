namespace EduQuest.Application.Abstractions.Persistence;

public sealed record CursorPage<TItem>(
    IReadOnlyList<TItem> Items,
    string? NextCursor,
    bool HasMore);
