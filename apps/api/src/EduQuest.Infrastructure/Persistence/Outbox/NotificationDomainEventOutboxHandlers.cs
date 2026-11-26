using System.Text.Json;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Billing.Payments;
using EduQuest.Domain.Billing.Subscriptions;
using EduQuest.Domain.Core.Employees;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Outbox;

public sealed class OffboardingNotificationOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    public string EventTypeFullName => typeof(EmployeeStatusChangedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<EmployeeStatusChangedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null || !evt.RequiresOffboardingReview) return;

        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.EmployeeOffboarding, nameof(Employee), evt.EmployeeId.ToString(), evt.EventId);
        if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct)) return;

        dbContext.Notifications.Add(Notification.Create(
            dedup,
            "RULE-EMP-OFFBOARDING",
            NotificationTriggerType.EmployeeOffboarding,
            NotificationSeverity.High,
            "*",
            $"Offboarding Access Review Required: {evt.EmployeeBusinessId}",
            $"Employee {evt.EmployeeBusinessId} transitioned from {evt.PreviousStatus} to {evt.NewStatus}. Review and revoke external SaaS seats.",
            nameof(Employee),
            evt.EmployeeId.ToString(),
            $"/core/employees/{evt.EmployeeId}",
            evt.OccurredAtUtc));
        await dbContext.SaveChangesAsync(ct);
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

        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.AccessGranted, nameof(AccessAssignment), evt.AccessAssignmentId.ToString(), evt.EventId);
        if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct)) return;

        dbContext.Notifications.Add(Notification.Create(
            dedup,
            "RULE-ACCESS-GRANTED",
            NotificationTriggerType.AccessGranted,
            NotificationSeverity.Info,
            "*",
            $"Service Access Granted ({evt.AccessRole})",
            $"Access assignment {evt.AccessAssignmentId} granted by {evt.GrantedByActorId}.",
            nameof(AccessAssignment),
            evt.AccessAssignmentId.ToString(),
            $"/core/employees/{evt.EmployeeId}",
            evt.OccurredAtUtc));
        await dbContext.SaveChangesAsync(ct);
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

        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.AccessRemoved, nameof(AccessAssignment), evt.AccessAssignmentId.ToString(), evt.EventId);
        if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct)) return;

        dbContext.Notifications.Add(Notification.Create(
            dedup,
            "RULE-ACCESS-REMOVED",
            NotificationTriggerType.AccessRemoved,
            NotificationSeverity.Info,
            "*",
            "Service Access Removed",
            $"Access assignment {evt.AccessAssignmentId} removed ({evt.RemovalReason}).",
            nameof(AccessAssignment),
            evt.AccessAssignmentId.ToString(),
            $"/core/employees/{evt.EmployeeId}",
            evt.OccurredAtUtc));
        await dbContext.SaveChangesAsync(ct);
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

        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.SubscriptionDueVerified, nameof(Subscription), evt.SubscriptionId.ToString(), evt.EventId);
        if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct)) return;

        dbContext.Notifications.Add(Notification.Create(
            dedup,
            "RULE-SUB-VERIFIED",
            NotificationTriggerType.SubscriptionDueVerified,
            NotificationSeverity.Info,
            "*",
            $"Subscription Due Date Verified: {evt.SubscriptionBusinessId}",
            $"Next due date {evt.VerifiedNextDueDate:yyyy-MM-dd} marked {evt.VerificationStatus} by {evt.VerifiedByActorId}.",
            nameof(Subscription),
            evt.SubscriptionId.ToString(),
            $"/billing/subscriptions/{evt.SubscriptionId}",
            evt.OccurredAtUtc));
        await dbContext.SaveChangesAsync(ct);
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

        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.PaymentRecorded, nameof(Payment), evt.PaymentId.ToString(), evt.EventId);
        if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct)) return;

        dbContext.Notifications.Add(Notification.Create(
            dedup,
            "RULE-PAYMENT-RECORDED",
            NotificationTriggerType.PaymentRecorded,
            NotificationSeverity.Info,
            "*",
            $"Payment Recorded: {evt.PaymentBusinessId}",
            $"Recorded {evt.Amount:F2} {evt.CurrencyCode} on {evt.PaidOnDate:yyyy-MM-dd} for subscription {evt.SubscriptionId}.",
            nameof(Subscription),
            evt.SubscriptionId.ToString(),
            $"/billing/subscriptions/{evt.SubscriptionId}/payments",
            evt.OccurredAtUtc));
        await dbContext.SaveChangesAsync(ct);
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

        var dedup = NotificationDeduplicationPolicy.ForDomainEvent(
            NotificationTriggerType.PaymentVoided, nameof(Payment), evt.VoidEntryId.ToString(), evt.EventId);
        if (await dbContext.Notifications.AsNoTracking().AnyAsync(n => n.DeduplicationKey == dedup, ct)) return;

        dbContext.Notifications.Add(Notification.Create(
            dedup,
            "RULE-PAYMENT-VOIDED",
            NotificationTriggerType.PaymentVoided,
            NotificationSeverity.Warning,
            "*",
            $"Payment Voided: {evt.VoidBusinessId}",
            $"Compensating void ({evt.OffsettingAmount:F2} {evt.CurrencyCode}) recorded against payment {evt.OriginalPaymentId}: {evt.VoidReason}",
            nameof(Subscription),
            evt.SubscriptionId.ToString(),
            $"/billing/subscriptions/{evt.SubscriptionId}/payments",
            evt.OccurredAtUtc));
        await dbContext.SaveChangesAsync(ct);
    }
}
