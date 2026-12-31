namespace EduQuest.Domain.Billing.PurchaseRequests;

/// <summary>The one place that decides when a bill is shown and when its purchase request is made.</summary>
public static class PaymentTimingPolicy
{
    public const int DefaultReminderDays = 7;
    public const int MaxDays = 90;

    public static bool IsAllowed(int? days) => days is null or (>= 0 and <= MaxDays);

    /// <summary>The subscription's own value, then the notification rule, then the default.</summary>
    public static int ReminderDays(int? ownDays, int? ruleDays) => ownDays ?? ruleDays ?? DefaultReminderDays;

    public static int RequestDays(int? ownDays, int reminderDays) => ownDays ?? reminderDays;

    public static DateOnly StartsOn(DateOnly dueDate, int daysBefore) => dueDate.AddDays(-daysBefore);

    /// <summary>True from the chosen day onwards, including when the bill is late.</summary>
    public static bool HasStarted(DateOnly today, DateOnly dueDate, int daysBefore) =>
        today >= StartsOn(dueDate, daysBefore);

    /// <summary>Negative when the bill is late.</summary>
    public static int DaysUntilDue(DateOnly today, DateOnly dueDate) => dueDate.DayNumber - today.DayNumber;
}
