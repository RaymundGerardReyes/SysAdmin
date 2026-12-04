using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Governance.Outbox.Queries;

public sealed record ListDeadLetterOutboxQuery(int Limit = 25)
    : IQuery<IReadOnlyList<DeadLetterOutboxItemDto>>
{
    public string QueryName => "Governance.ListDeadLetterOutbox";
}

public sealed class ListDeadLetterOutboxValidator : AbstractValidator<ListDeadLetterOutboxQuery>
{
    public ListDeadLetterOutboxValidator()
    {
        RuleFor(x => x.Limit).InclusiveBetween(1, 100);
    }
}

public sealed class ListDeadLetterOutboxHandler(IOutboxRepository outboxRepository)
    : IQueryHandler<ListDeadLetterOutboxQuery, IReadOnlyList<DeadLetterOutboxItemDto>>
{
    public async Task<Result<IReadOnlyList<DeadLetterOutboxItemDto>>> HandleAsync(
        ListDeadLetterOutboxQuery query,
        CancellationToken ct)
    {
        var items = await outboxRepository.ListDeadLetteredAsync(query.Limit, ct);
        return Result<IReadOnlyList<DeadLetterOutboxItemDto>>.Success(items);
    }
}
