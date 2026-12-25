namespace EduQuest.Domain.Billing.Subscriptions;

public enum CalculatedDueStatus
{
    Unverified = 0,
    Current = 1,
    Upcoming = 2,
    DueSoon = 3,
    Overdue = 4,
    Inactive = 5
}
