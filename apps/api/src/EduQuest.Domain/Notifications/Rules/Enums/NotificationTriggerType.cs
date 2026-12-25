namespace EduQuest.Domain.Notifications.Rules;

public enum NotificationTriggerType
{
    EmployeeOffboarding = 1,
    AccessGranted = 2,
    AccessRemoved = 3,
    SubscriptionDueSoon = 4,
    SubscriptionOverdue = 5,
    SubscriptionDueVerified = 6,
    PaymentRecorded = 7,
    PaymentVoided = 8,
    ServiceAccountUnverified = 9,
    RecordFieldsRestored = 10,
    HeadingSectionVisibilityChanged = 11,
    UserSessionsRevoked = 12,
    MigrationRehearsalCompleted = 13,
    CredentialReleaseIssued = 14,
    ServiceAccountCredentialRotated = 15
}
