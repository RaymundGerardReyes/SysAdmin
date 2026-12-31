namespace EduQuest.Domain.Reporting.CrmDistribution;

public enum CrmReportKind
{
    UpcomingItineraries = 1,
    ActivityLogs = 2
}

public enum CrmScheduleSourceKind
{
    StagedFile = 1,
    GoogleSheet = 2,
    ZohoBiginLiveApi = 3
}

public enum CrmDeliveryVisibilityMode
{
    /// <summary>
    /// Posts executive summary + EduQuest portal link in Space; only allowlisted emails can view/download.
    /// </summary>
    RestrictedPortalVaultLink = 1,

    /// <summary>
    /// Uploads native file attachment privately into 1:1 Google Chat DMs for allowlisted emails only.
    /// </summary>
    DirectMessagePerAuthorizedEmail = 2,

    /// <summary>
    /// Uploads native file attachment directly into the chosen Space (paired with membership audit).
    /// </summary>
    DirectSpaceAttachmentWithMembershipAudit = 3
}

public enum CrmScheduleCadence
{
    Once = 1,
    Daily = 2,
    Weekly = 3,
    Monthly = 4
}

public enum CrmScheduleStatus
{
    Active = 1,
    Paused = 2,
    Completed = 3,
    RequiresOAuthReconnect = 4
}

public enum CrmDeliveryStatus
{
    Pending = 1,
    Delivered = 2,
    PartiallyDelivered = 3,
    Failed = 4,
    Expired = 5
}
