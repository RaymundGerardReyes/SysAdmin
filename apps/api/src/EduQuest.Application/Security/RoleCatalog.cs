namespace EduQuest.Application.Security;

public sealed record DefaultRoleDefinition(
    string Code,
    string Name,
    string Description,
    IReadOnlyList<string> PermissionCodes);

/// <summary>
/// Canonical default RBAC role catalog used by `--seed-bootstrap` to initialize a fresh database.
/// </summary>
public static class RoleCatalog
{
    public static readonly IReadOnlyList<DefaultRoleDefinition> All =
    [
        new(
            "ADMIN",
            "System Administrator",
            "Unrestricted wildcard super-admin across all EduQuest modules.",
            [PermissionCatalog.WildcardSuperAdmin]),
        new(
            "HRADMIN",
            "HR Administrator",
            "Manages departments, employee profiles, offboarding, and access visibility.",
            [
                "Reporting.GetWorkspaceOverview", "Reporting.ExecuteAuthorizedRankedSearch", "Reporting.ExportSummarySheet", "Reporting.ExportReportFiles",
                "Reporting.AnalyzeCrmItineraries", "Reporting.AnalyzeCrmActivityLogs",
                "Reporting.ForwardCrmReportToChat", "Reporting.ManageCrmAutoSendSchedules", "Reporting.ViewSharedCrmReport",
                "Notifications.ListUserNotifications", "Notifications.MarkNotificationRead", "Notifications.DismissNotification", "Notifications.MarkAllNotificationsRead",
                "Core.ListDepartments", "Core.GetDepartmentById", "Core.CreateDepartment", "Core.UpdateDepartment", "Core.AssignDepartmentHead", "Core.ClearDepartmentHead",
                "Core.ListEmployees", "Core.GetEmployee360Profile", "Core.CreateEmployee", "Core.UpdateEmployeeDepartment", "Core.UpdateEmployeeStatus", "Core.ResolveDuplicatePerson", "Core.UpdateEmployeeProfile",
                "Access.GetEmployeesByService", "Access.GetServicesByEmployee"
            ]),
        new(
            "ITOPS",
            "IT Operations",
            "Manages third-party services, service accounts, provider verification, and employee access seats.",
            [
                "Reporting.GetWorkspaceOverview", "Reporting.ExecuteAuthorizedRankedSearch",
                "Notifications.ListUserNotifications", "Notifications.MarkNotificationRead", "Notifications.DismissNotification", "Notifications.MarkAllNotificationsRead",
                "Core.ListEmployees", "Core.GetEmployee360Profile",
                "Access.ListServices", "Access.CreateService", "Access.GetServiceById", "Access.UpdateService",
                "Access.ListServiceAccounts", "Access.CreateServiceAccount", "Access.GetServiceAccountById", "Access.UpdateServiceAccount",
                "Access.RecordProviderVerification", "Access.UpdateExternalAccountStatus",
                "Access.GetEmployeesByService", "Access.GetServicesByEmployee", "Access.GrantEmployeeAccess", "Access.RemoveEmployeeAccess",
                "Access.IssueCredentialRelease", "Access.RevokeCredentialRelease", "Access.GetCredentialReleaseStatus", "Access.ListAssignmentCredentialReleases",
                "Notifications.GetEmployeeChatIdentity", "Notifications.UpsertEmployeeChatIdentity"
            ]),
        new(
            "FINANCE",
            "Finance Controller",
            "Manages subscriptions, verified due dates, and the append-only payment ledger.",
            [
                "Reporting.GetWorkspaceOverview", "Reporting.ExecuteAuthorizedRankedSearch", "Reporting.ExportSummarySheet", "Reporting.ExportReportFiles",
                "Reporting.AnalyzeCrmItineraries", "Reporting.AnalyzeCrmActivityLogs",
                "Reporting.ForwardCrmReportToChat", "Reporting.ManageCrmAutoSendSchedules", "Reporting.ViewSharedCrmReport",
                "Notifications.ListUserNotifications", "Notifications.MarkNotificationRead", "Notifications.DismissNotification", "Notifications.MarkAllNotificationsRead",
                "Billing.GetSubscriptionDueSummary", "Billing.CreateSubscription", "Billing.UpdateVerifiedNextDue", "Billing.GetSubscriptionById",
                "Billing.UpdateSubscription", "Billing.ChangeSubscriptionStatus", "Billing.ListPaymentHistory", "Billing.RecordPaymentTransaction", "Billing.VoidPaymentTransaction",
                "Billing.GetPurchaseRequestDetails", "Billing.SavePurchaseRequestDetails", "Billing.PreviewRenewalSummary",
                "Billing.ListPaymentsDue", "Billing.ListPurchaseRequests", "Billing.RetryPurchaseRequest"
            ]),
        new(
            "AUDITOR",
            "Compliance Auditor",
            "Read-only access to workspace master data, billing ledgers, reporting, and audit history.",
            [
                "Reporting.GetWorkspaceOverview", "Reporting.ExecuteAuthorizedRankedSearch",
                "Reporting.AnalyzeCrmItineraries", "Reporting.AnalyzeCrmActivityLogs",
                "Reporting.ForwardCrmReportToChat", "Reporting.ManageCrmAutoSendSchedules", "Reporting.ViewSharedCrmReport",
                "Notifications.ListUserNotifications", "Notifications.MarkNotificationRead", "Notifications.DismissNotification", "Notifications.MarkAllNotificationsRead",
                "Core.ListDepartments", "Core.GetDepartmentById", "Core.ListEmployees", "Core.GetEmployee360Profile",
                "Access.ListServices", "Access.GetServiceById", "Access.ListServiceAccounts", "Access.GetServiceAccountById",
                "Access.GetEmployeesByService", "Access.GetServicesByEmployee",
                "Billing.GetSubscriptionDueSummary", "Billing.GetSubscriptionById", "Billing.ListPaymentHistory",
                "Billing.GetPurchaseRequestDetails", "Billing.PreviewRenewalSummary", "Billing.ListPaymentsDue", "Billing.ListPurchaseRequests",
                "Access.GetCredentialReleaseStatus", "Access.ListAssignmentCredentialReleases",
                "Governance.SearchAuditEvents", "Governance.GetAuditEventById", "Governance.CompareRecordVersionDiff", "Governance.ListRecordVersions"
            ]),
        new(
            "GOVERNANCEADMIN",
            "Governance Administrator",
            "Manages audit trails, safe restore, section visibility, outbox DLQ replay, and migration control plane.",
            [
                "Reporting.GetWorkspaceOverview", "Reporting.ExecuteAuthorizedRankedSearch",
                "Reporting.AnalyzeCrmItineraries", "Reporting.AnalyzeCrmActivityLogs",
                "Reporting.ForwardCrmReportToChat", "Reporting.ManageCrmAutoSendSchedules", "Reporting.ViewSharedCrmReport",
                "Notifications.ListUserNotifications", "Notifications.MarkNotificationRead", "Notifications.DismissNotification", "Notifications.MarkAllNotificationsRead",
                "Notifications.ListNotificationRules", "Notifications.UpsertNotificationRule", "Notifications.DispatchEventNotification", "Notifications.EvaluateFutureDueNotifications",
                "Governance.SearchAuditEvents", "Governance.GetAuditEventById", "Governance.CompareRecordVersionDiff", "Governance.SafeRestoreRecordFields",
                "Governance.ListRecordVersions", "Governance.ListHiddenSections", "Governance.HideHeadingSections", "Governance.RestoreHeadingSection",
                "Governance.ListDeadLetterOutbox", "Governance.ReplayDeadLetterOutbox",
                "Migration.ListContractStatuses", "Migration.ExecuteContractSafetyGate", "Migration.RunWorkbookInventory",
                "Migration.ListQualityExceptions", "Migration.RunDataQualityProfiler", "Migration.TriageQualityException",
                "Migration.GetMigrationReconciliationReport", "Migration.ExecuteMigrationRehearsal", "Migration.ExecuteControlledCutover",
                "Migration.GetLoginRegistrySyncHealth", "Migration.SyncLoginRegistrySheet"
            ]),
        new(
            "SECURITYADMIN",
            "Security Administrator",
            "Manages application users, sessions, Google identity rebinds, RBAC roles, and ABAC resource policies.",
            [
                "Reporting.GetWorkspaceOverview",
                "Notifications.ListUserNotifications", "Notifications.MarkNotificationRead", "Notifications.DismissNotification", "Notifications.MarkAllNotificationsRead",
                "Identity.RebindGoogleIdentity", "Identity.RevokeUserSessions", "Identity.EmergencyDisableUser",
                "Identity.ListApplicationUsers", "Identity.GetApplicationUserById", "Identity.CreateApplicationUser", "Identity.UpdateApplicationUser",
                "Identity.SuspendApplicationUser", "Identity.ReactivateApplicationUser", "Identity.ListUserSessions",
                "Identity.ListRoles", "Identity.ListPermissions", "Identity.CreateRole", "Identity.SetRolePermissions",
                "Identity.AssignUserRole", "Identity.RevokeUserRole",
                "Identity.ListResourcePolicies", "Identity.CreateResourcePolicy", "Identity.DeleteResourcePolicy",
                "Access.RevokeCredentialRelease", "Access.GetCredentialReleaseStatus", "Access.ListAssignmentCredentialReleases",
                "Notifications.GetEmployeeChatIdentity", "Notifications.UpsertEmployeeChatIdentity"
            ]),
        new(
            "STAFF",
            "Staff Member",
            "Standard workspace overview and personal notification inbox access.",
            [
                "Reporting.GetWorkspaceOverview",
                "Notifications.ListUserNotifications", "Notifications.MarkNotificationRead", "Notifications.DismissNotification", "Notifications.MarkAllNotificationsRead"
            ])
    ];
}
