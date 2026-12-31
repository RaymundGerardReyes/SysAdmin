namespace EduQuest.Application.Security;

public sealed record PermissionDefinition(
    string Code,
    string Module,
    string Description);

/// <summary>
/// Single source of truth for all RBAC operation codes evaluated by ServerAuthorizationService.
/// Every IControlledCommand.CommandName and IQuery.QueryName must appear here.
/// </summary>
public static class PermissionCatalog
{
    public const string WildcardSuperAdmin = "*";

    public static readonly IReadOnlyList<PermissionDefinition> All =
    [
        // Identity — Existing v1.2.0
        new("Identity.BindFirstLoginGoogleIdentity", "Identity", "Bind a first-login Google OIDC subject to an application user."),
        new("Identity.CompleteGoogleLogin", "Identity", "Complete Google OIDC sign-in and issue an application session."),
        new("Identity.RebindGoogleIdentity", "Identity", "Privileged administrative rebind of a user's Google OIDC subject."),
        new("Identity.GetCurrentSession", "Identity", "Read the authenticated actor's current session details."),
        new("Identity.RevokeUserSessions", "Identity", "Revoke all active sessions for a target user."),
        new("Identity.EmergencyDisableUser", "Identity", "Emergency-disable a user and revoke all active sessions."),

        // Identity — Wave A
        new("Identity.ListApplicationUsers", "Identity", "List and search application user accounts."),
        new("Identity.GetApplicationUserById", "Identity", "View detailed profile and standing of an application user."),
        new("Identity.CreateApplicationUser", "Identity", "Create a new application user record."),
        new("Identity.UpdateApplicationUser", "Identity", "Update application user profile, employee link, and vault reference."),
        new("Identity.SuspendApplicationUser", "Identity", "Suspend an application user and revoke all active sessions."),
        new("Identity.ReactivateApplicationUser", "Identity", "Reactivate a suspended or emergency-disabled user."),
        new("Identity.ListUserSessions", "Identity", "Inspect active and historical sessions for a user."),
        new("Identity.SignOutCurrentSession", "Identity", "Revoke the authenticated actor's own active session."),
        new("Identity.ListRoles", "Identity", "List configured RBAC roles."),
        new("Identity.ListPermissions", "Identity", "List seeded RBAC permission definitions."),
        new("Identity.CreateRole", "Identity", "Create a new RBAC role."),
        new("Identity.SetRolePermissions", "Identity", "Replace the permission set assigned to an RBAC role."),
        new("Identity.AssignUserRole", "Identity", "Assign an RBAC role to an application user."),
        new("Identity.RevokeUserRole", "Identity", "Revoke an RBAC role from an application user."),
        new("Identity.ListResourcePolicies", "Identity", "List scoped ABAC allow/deny resource policies."),
        new("Identity.CreateResourcePolicy", "Identity", "Create a scoped ABAC resource policy."),
        new("Identity.DeleteResourcePolicy", "Identity", "Delete a scoped ABAC resource policy."),

        // Core — Existing v1.2.0 + Wave A
        new("Core.ListDepartments", "Core", "List departments with cursor pagination."),
        new("Core.GetDepartmentById", "Core", "View department details."),
        new("Core.CreateDepartment", "Core", "Create a new department."),
        new("Core.UpdateDepartment", "Core", "Update department details and status."),
        new("Core.AssignDepartmentHead", "Core", "Assign an active employee as department head."),
        new("Core.ClearDepartmentHead", "Core", "Remove the assigned head from a department."),
        new("Core.ListEmployees", "Core", "List employees with cursor pagination."),
        new("Core.GetEmployee360Profile", "Core", "View employee 360 profile including access assignments."),
        new("Core.CreateEmployee", "Core", "Create a new employee record."),
        new("Core.UpdateEmployeeDepartment", "Core", "Transfer an employee to another active department."),
        new("Core.UpdateEmployeeStatus", "Core", "Update employee employment status."),
        new("Core.ResolveDuplicatePerson", "Core", "Resolve a duplicate person review flag."),
        new("Core.UpdateEmployeeProfile", "Core", "Update an employee's name, work email, and job title."),

        // Access — Existing v1.2.0 + Wave A
        new("Access.ListServices", "Access", "List third-party services."),
        new("Access.CreateService", "Access", "Create a third-party service catalog entry."),
        new("Access.GetServiceById", "Access", "View a third-party service catalog entry."),
        new("Access.UpdateService", "Access", "Update third-party service metadata."),
        new("Access.ListServiceAccounts", "Access", "List service accounts for a service."),
        new("Access.CreateServiceAccount", "Access", "Create a service account with vault reference."),
        new("Access.GetServiceAccountById", "Access", "View a third-party service account."),
        new("Access.UpdateServiceAccount", "Access", "Update service account details and vault reference."),
        new("Access.RecordProviderVerification", "Access", "Record external provider verification for a service account."),
        new("Access.UpdateExternalAccountStatus", "Access", "Update external account status with shared-account protection."),
        new("Access.GetEmployeesByService", "Access", "List employees assigned to a service."),
        new("Access.GetServicesByEmployee", "Access", "List services assigned to an employee."),
        new("Access.GrantEmployeeAccess", "Access", "Grant an employee access to a service account."),
        new("Access.RemoveEmployeeAccess", "Access", "Remove an employee's access assignment."),
        new("Access.IssueCredentialRelease", "Access", "Issue a protected one-time credential release for an active assignment."),
        new("Access.RevokeCredentialRelease", "Access", "Revoke a pending credential release before redemption."),
        new("Access.GetCredentialReleaseStatus", "Access", "Inspect non-secret metadata and delivery status of a credential release."),
        new("Access.RedeemCredentialRelease", "Access", "Redeem a recipient-bound one-time credential release."),
        new("Access.ListAssignmentCredentialReleases", "Access", "List credential releases issued for an access assignment."),

        // Billing — Existing v1.2.0 + Wave A
        new("Billing.GetSubscriptionDueSummary", "Billing", "View subscription due summaries."),
        new("Billing.CreateSubscription", "Billing", "Create a new subscription."),
        new("Billing.UpdateVerifiedNextDue", "Billing", "Verify and update a subscription's next due date."),
        new("Billing.GetSubscriptionById", "Billing", "View subscription details and due verification state."),
        new("Billing.UpdateSubscription", "Billing", "Update subscription plan, billing cycle, and expected amount."),
        new("Billing.ChangeSubscriptionStatus", "Billing", "Transition a subscription between Active, Paused, and terminal Cancelled states."),
        new("Billing.ListPaymentHistory", "Billing", "List append-only payment ledger history."),
        new("Billing.RecordPaymentTransaction", "Billing", "Record a payment transaction against a verified subscription."),
        new("Billing.VoidPaymentTransaction", "Billing", "Append a compensating void payment transaction."),
        new("Billing.GetPurchaseRequestDetails", "Billing", "View the supplier and category details used for purchase requests."),
        new("Billing.SavePurchaseRequestDetails", "Billing", "Edit the supplier and category details used for purchase requests."),
        new("Billing.PreviewRenewalSummary", "Billing", "Open the subscription renewal summary PDF."),
        new("Billing.ListPaymentsDue", "Billing", "See which bills need payment on Overview."),
        new("Billing.ListPurchaseRequests", "Billing", "View the purchase requests made for a subscription."),
        new("Billing.RetryPurchaseRequest", "Billing", "Send a failed or held purchase request again."),

        // Governance — Existing v1.2.0 + Wave B
        new("Governance.SearchAuditEvents", "Governance", "Search audit events."),
        new("Governance.GetAuditEventById", "Governance", "View an audit event and its redacted field changes."),
        new("Governance.CompareRecordVersionDiff", "Governance", "Compare a historical record version against live state."),
        new("Governance.SafeRestoreRecordFields", "Governance", "Selectively restore approved fields from a record version."),
        new("Governance.ListRecordVersions", "Governance", "List historical record versions for safe restore."),
        new("Governance.ListHiddenSections", "Governance", "List hidden document heading sections."),
        new("Governance.HideHeadingSections", "Governance", "Hide document heading sections with hierarchy normalization."),
        new("Governance.RestoreHeadingSection", "Governance", "Restore a hidden document heading section."),
        new("Governance.ListDeadLetterOutbox", "Governance", "Inspect dead-lettered outbox messages."),
        new("Governance.ReplayDeadLetterOutbox", "Governance", "Requeue a dead-lettered outbox message for retry."),

        // Notifications — Existing v1.2.0 + Wave B
        new("Notifications.ListUserNotifications", "Notifications", "List notifications in the user's inbox."),
        new("Notifications.MarkNotificationRead", "Notifications", "Mark a notification as read."),
        new("Notifications.DismissNotification", "Notifications", "Dismiss an in-app notification."),
        new("Notifications.MarkAllNotificationsRead", "Notifications", "Mark all unread visible notifications as read for the current actor."),
        new("Notifications.ListNotificationRules", "Notifications", "List notification trigger rules."),
        new("Notifications.UpsertNotificationRule", "Notifications", "Create or update a notification trigger rule."),
        new("Notifications.DispatchEventNotification", "Notifications", "Dispatch a deduplicated event notification."),
        new("Notifications.EvaluateFutureDueNotifications", "Notifications", "Evaluate and dispatch future-due billing notifications."),
        new("Notifications.GetEmployeeChatIdentity", "Notifications", "Inspect verified Google Chat identity mapping for an employee."),
        new("Notifications.UpsertEmployeeChatIdentity", "Notifications", "Register or update verified Google Chat identity mapping for an employee."),

        // Reporting — Existing v1.2.0 + Wave B + CRM Intelligence
        new("Reporting.ExecuteAuthorizedRankedSearch", "Reporting", "Execute authorized ranked search across workspace entities."),
        new("Reporting.GetWorkspaceOverview", "Reporting", "View workspace overview KPI dashboard."),
        new("Reporting.ExportSummarySheet", "Reporting", "Export a reporting summary dataset to Google Sheets."),
        new("Reporting.ExportReportFiles", "Reporting", "Preview and download operational reports in XLSX, CSV, PDF, and DOCX formats."),
        new("Reporting.AnalyzeCrmItineraries", "Reporting", "Analyze and export Bigin/CRM Upcoming Itineraries in XLSX, CSV, and A3 PDF formats."),
        new("Reporting.AnalyzeCrmActivityLogs", "Reporting", "Analyze and export Bigin/CRM Activity Intelligence and Call/Talk KPI reports."),
        new("Reporting.ForwardCrmReportToChat", "Reporting", "Forward filtered CRM Intelligence reports directly to Google Chat spaces or direct messages."),
        new("Reporting.ManageCrmAutoSendSchedules", "Reporting", "Create, pause, resume, and run automated time-frame CRM Intelligence auto-send schedules."),
        new("Reporting.ViewSharedCrmReport", "Reporting", "View and download an email-authorized shared CRM Intelligence report."),

        // Migration — Existing v1.2.0 + Wave C
        new("Migration.ListContractStatuses", "Migration", "List workbook schema contract statuses."),
        new("Migration.ExecuteContractSafetyGate", "Migration", "Evaluate schema contract safety gate for a workbook."),
        new("Migration.RunWorkbookInventory", "Migration", "Run workbook inventory discovery."),
        new("Migration.ListQualityExceptions", "Migration", "List data quality exceptions."),
        new("Migration.RunDataQualityProfiler", "Migration", "Run data quality profiler on staged workbook data."),
        new("Migration.TriageQualityException", "Migration", "Triage a data quality exception disposition."),
        new("Migration.GetMigrationReconciliationReport", "Migration", "View migration rehearsal reconciliation scorecards."),
        new("Migration.ExecuteMigrationRehearsal", "Migration", "Execute a contract-guarded migration rehearsal."),
        new("Migration.ExecuteControlledCutover", "Migration", "Execute a gated live migration cutover from Google Sheets."),
        new("Migration.GetLoginRegistrySyncHealth", "Migration", "View Login Registry sync health."),
        new("Migration.SyncLoginRegistrySheet", "Migration", "Run Login Registry sheet synchronization."),

        // Integrations — Personal Google Chat Inbox (v1.12.0)
        new("Integrations.GetGoogleChatConnectionStatus", "Integrations", "Inspect the current user's personal Google Chat OAuth connection status."),
        new("Integrations.ConnectGoogleChatInbox", "Integrations", "Connect the current user's personal Google Chat inbox via OAuth."),
        new("Integrations.DisconnectGoogleChatInbox", "Integrations", "Disconnect and revoke the current user's personal Google Chat inbox."),
        new("Integrations.ListGoogleChatSpaces", "Integrations", "List the current user's personal Google Chat spaces and direct messages."),
        new("Integrations.ListGoogleChatMessages", "Integrations", "List messages in a Google Chat space for the current user."),
        new("Integrations.SendGoogleChatMessage", "Integrations", "Send a message in a Google Chat space as the current user."),
        new("Integrations.MarkGoogleChatSpaceRead", "Integrations", "Update the current user's read state in a Google Chat space."),

        // Integrations — Zoho Bigin GET-Only API Gateway
        new("Integrations.GetZohoBiginStatus", "Integrations", "Inspect org-wide Zoho Bigin API gateway status, sync freshness, and pre-flight health."),
        new("Integrations.ManageZohoBigin", "Integrations", "Connect, disconnect, and run pre-flight verification on the org-wide Zoho Bigin API gateway."),
        new("Integrations.SyncZohoBiginNow", "Integrations", "Trigger an immediate incremental or backfill GET-only sync from Zoho Bigin API v2.")
    ];

    public static readonly IReadOnlySet<string> KnownCodes =
        new HashSet<string>(All.Select(p => p.Code), StringComparer.Ordinal);
}
