using System.Text.Json;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;

namespace EduQuest.Infrastructure.Persistence.Outbox;

public sealed class OffboardingNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(EmployeeStatusChangedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<EmployeeStatusChangedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null || !evt.RequiresOffboardingReview) return;

        await OutboxNotificationDispatcher.DispatchAsync(
            dbContext, NotificationTriggerType.EmployeeOffboarding, "RULE-EMP-OFFBOARDING",
            NotificationSeverity.High, "*", nameof(Employee), evt.EmployeeId.ToString(), evt.EventId,
            $"Offboarding Access Review Required: {evt.EmployeeBusinessId}",
            $"Employee {evt.EmployeeBusinessId} transitioned from {evt.PreviousStatus} to {evt.NewStatus}. Review and revoke external SaaS seats.",
            $"/core/employees/{evt.EmployeeId}", evt.OccurredAtUtc, ct);
    }
}

public sealed class AccessGrantedNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(EmployeeAccessGrantedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<EmployeeAccessGrantedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        await OutboxNotificationDispatcher.DispatchAsync(
            dbContext, NotificationTriggerType.AccessGranted, "RULE-ACCESS-GRANTED",
            NotificationSeverity.Info, "*", nameof(AccessAssignment), evt.AccessAssignmentId.ToString(), evt.EventId,
            $"Service Access Granted ({evt.AccessRole})",
            $"Access assignment {evt.AccessAssignmentId} granted by {evt.GrantedByActorId}.",
            $"/core/employees/{evt.EmployeeId}", evt.OccurredAtUtc, ct);
    }
}

public sealed class AccessRemovedNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(EmployeeAccessRemovedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<EmployeeAccessRemovedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        await OutboxNotificationDispatcher.DispatchAsync(
            dbContext, NotificationTriggerType.AccessRemoved, "RULE-ACCESS-REMOVED",
            NotificationSeverity.Info, "*", nameof(AccessAssignment), evt.AccessAssignmentId.ToString(), evt.EventId,
            "Service Access Removed",
            $"Access assignment {evt.AccessAssignmentId} removed ({evt.RemovalReason}).",
            $"/core/employees/{evt.EmployeeId}", evt.OccurredAtUtc, ct);
    }
}

public sealed class SubscriptionDueVerifiedNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(SubscriptionDueVerifiedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<SubscriptionDueVerifiedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        await OutboxNotificationDispatcher.DispatchAsync(
            dbContext, NotificationTriggerType.SubscriptionDueVerified, "RULE-SUB-VERIFIED",
            NotificationSeverity.Info, "*", nameof(Subscription), evt.SubscriptionId.ToString(), evt.EventId,
            $"Subscription Due Date Verified: {evt.SubscriptionBusinessId}",
            $"Next due date {evt.VerifiedNextDueDate:yyyy-MM-dd} marked {evt.VerificationStatus} by {evt.VerifiedByActorId}.",
            $"/billing/subscriptions/{evt.SubscriptionId}", evt.OccurredAtUtc, ct);
    }
}

public sealed class PaymentRecordedNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(PaymentRecordedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<PaymentRecordedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        await OutboxNotificationDispatcher.DispatchAsync(
            dbContext, NotificationTriggerType.PaymentRecorded, "RULE-PAYMENT-RECORDED",
            NotificationSeverity.Info, "*", nameof(Payment), evt.PaymentId.ToString(), evt.EventId,
            $"Payment Recorded: {evt.PaymentBusinessId}",
            $"Recorded {evt.Amount:F2} {evt.CurrencyCode} on {evt.PaidOnDate:yyyy-MM-dd} for subscription {evt.SubscriptionId}.",
            $"/billing/subscriptions/{evt.SubscriptionId}/payments", evt.OccurredAtUtc, ct);
    }
}

public sealed class PaymentVoidedNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(PaymentVoidedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<PaymentVoidedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        await OutboxNotificationDispatcher.DispatchAsync(
            dbContext, NotificationTriggerType.PaymentVoided, "RULE-PAYMENT-VOIDED",
            NotificationSeverity.Warning, "*", nameof(Payment), evt.VoidEntryId.ToString(), evt.EventId,
            $"Payment Voided: {evt.VoidBusinessId}",
            $"Compensating void ({evt.OffsettingAmount:F2} {evt.CurrencyCode}) recorded against payment {evt.OriginalPaymentId}: {evt.VoidReason}",
            $"/billing/subscriptions/{evt.SubscriptionId}/payments", evt.OccurredAtUtc, ct);
    }
}
