using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Governance.Outbox.Commands;

public sealed record OutboxReplayedDto(
    Guid OutboxMessageId,
    int PriorReplayCount,
    DateTimeOffset RequeuedAtUtc);

public sealed record ReplayDeadLetterOutboxCommand(
    Guid OutboxMessageId,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<OutboxReplayedDto>
{
    public string CommandName => "Governance.ReplayDeadLetterOutbox";
    public string? TargetEntityType => "OutboxMessage";
    public string? TargetEntityId => OutboxMessageId.ToString("D");
}

public sealed class ReplayDeadLetterOutboxValidator : AbstractValidator<ReplayDeadLetterOutboxCommand>
{
    public ReplayDeadLetterOutboxValidator()
    {
        RuleFor(x => x.OutboxMessageId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ReplayDeadLetterOutboxHandler(
    IOutboxRepository outboxRepository,
    IAuditRepository auditRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ReplayDeadLetterOutboxCommand, OutboxReplayedDto>
{
    private const int MaxManualReplays = 3;

    public async Task<Result<OutboxReplayedDto>> HandleAsync(
        ReplayDeadLetterOutboxCommand command,
        CancellationToken ct)
    {
        var canonicalId = command.OutboxMessageId.ToString("D");
        var priorReplays = await auditRepository.CountSuccessfulCommandEventsAsync(
            command.CommandName,
            canonicalId,
            ct);

        if (priorReplays >= MaxManualReplays)
        {
            return Error.PreconditionFailed(
                "OUTBOX_REPLAY_CAP_EXCEEDED",
                $"Outbox message '{canonicalId}' has already been manually replayed {priorReplays} time(s) (cap: {MaxManualReplays}).");
        }

        var utcNow = timeProvider.GetUtcNow();
        var requeued = await outboxRepository.RequeueDeadLetterAsync(command.OutboxMessageId, utcNow, ct);
        if (!requeued)
        {
            return Error.Conflict(
                "OUTBOX_NOT_DEAD_LETTERED",
                "The target outbox message is not in dead-lettered state or was already reprocessed.");
        }

        return new OutboxReplayedDto(command.OutboxMessageId, priorReplays, utcNow);
    }
}
