namespace EduQuest.Domain.Billing.PurchaseRequests;

public enum PurchaseRequestStatus
{
    /// <summary>Nothing has been created in Zoho yet.</summary>
    Planned = 1,
    Sending = 2,
    /// <summary>Zoho may or may not have it. Only looking it up is allowed.</summary>
    Checking = 3,
    /// <summary>In Zoho as a draft, still to be submitted.</summary>
    Created = 4,
    Submitted = 5,
    /// <summary>Waiting for a person.</summary>
    Held = 6,
    Failed = 7,
    Cancelled = 8
}
