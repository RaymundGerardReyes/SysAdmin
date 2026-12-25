namespace EduQuest.Domain.Identity.Users;

public enum ApplicationUserStatus
{
    PendingActivation = 1,
    Active = 2,
    Suspended = 3,
    EmergencyDisabled = 4
}

public enum RegistryDesiredStatus
{
    Enabled = 1,
    Disabled = 2,
    PendingReview = 3
}

/// <summary>
/// Bounded-context snapshot of linked employment eligibility (populated via Core outbox events in Slice 3).
/// </summary>
public enum LinkedEmploymentStanding
{
    NotLinked = 0,
    Active = 1,
    OnLeave = 2,
    Terminated = 3
}
