using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using FluentValidation;

namespace EduQuest.Application.Features.Notifications.Rules.Commands;

public sealed record UpsertNotificationRuleCommand(
    string Code,
    string Name,
    NotificationTriggerType TriggerType,
    int? LeadDays,
    NotificationSeverity Severity,
    string TargetRoleOrScope,
    bool IsEnabled,
    string? Description,
    long? ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<NotificationRuleDto>
{
    public string CommandName => "Notifications.UpsertNotificationRule";
    public string? TargetEntityType => nameof(NotificationRule);
}

public sealed class UpsertNotificationRuleValidator : AbstractValidator<UpsertNotificationRuleCommand>
{
    public UpsertNotificationRuleValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.TargetRoleOrScope).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpsertNotificationRuleHandler(INotificationRepository notificationRepository)
    : IControlledCommandHandler<UpsertNotificationRuleCommand, NotificationRuleDto>
{
    public async Task<Result<NotificationRuleDto>> HandleAsync(
        UpsertNotificationRuleCommand command,
        CancellationToken ct)
    {
        var existing = await notificationRepository.GetRuleByCodeAsync(command.Code.Trim().ToUpperInvariant(), ct);
        if (existing is null)
        {
            var created = NotificationRule.Create(
                command.Code,
                command.Name,
                command.TriggerType,
                command.LeadDays,
                command.Severity,
                command.TargetRoleOrScope,
                command.IsEnabled,
                command.Description);

            await notificationRepository.AddRuleAsync(created, ct);
            return new NotificationRuleDto(
                created.Id,
                created.Code,
                created.Name,
                created.TriggerType.ToString(),
                created.LeadDays,
                created.Severity.ToString(),
                created.TargetRoleOrScope,
                created.IsEnabled,
                created.Description,
                created.RowVersion);
        }

        if (command.ExpectedRowVersion.HasValue && existing.RowVersion != command.ExpectedRowVersion.Value)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Notification rule was modified by another actor. Reload and retry.");
        }

        existing.UpdateRule(
            command.Name,
            command.LeadDays,
            command.Severity,
            command.TargetRoleOrScope,
            command.IsEnabled,
            command.Description);

        return new NotificationRuleDto(
            existing.Id,
            existing.Code,
            existing.Name,
            existing.TriggerType.ToString(),
            existing.LeadDays,
            existing.Severity.ToString(),
            existing.TargetRoleOrScope,
            existing.IsEnabled,
            existing.Description,
            existing.RowVersion + 1);
    }
}

public sealed record ListNotificationRulesQuery : IQuery<IReadOnlyList<NotificationRuleDto>>
{
    public string QueryName => "Notifications.ListNotificationRules";
    public string? TargetEntityType => nameof(NotificationRule);
}

public sealed class ListNotificationRulesHandler(INotificationRepository notificationRepository)
    : IQueryHandler<ListNotificationRulesQuery, IReadOnlyList<NotificationRuleDto>>
{
    public async Task<Result<IReadOnlyList<NotificationRuleDto>>> HandleAsync(
        ListNotificationRulesQuery query,
        CancellationToken ct) =>
        Result<IReadOnlyList<NotificationRuleDto>>.Success(
            await notificationRepository.ListRulesAsync(ct));
}
