using EduQuest.Domain.Common;

namespace EduQuest.Domain.Access.Assignments;

public sealed class AccessAssignment : AggregateRoot<Guid>
{
    private AccessAssignment(
        Guid id,
        Guid serviceId,
        Guid serviceAccountId,
        Guid employeeId,
        string accessRole,
        EmployeeAccessStatus status,
        DateTimeOffset grantedAtUtc,
        string grantedByActorId)
        : base(id)
    {
        ServiceId = serviceId;
        ServiceAccountId = serviceAccountId;
        EmployeeId = employeeId;
        AccessRole = accessRole;
        Status = status;
        GrantedAtUtc = grantedAtUtc;
        GrantedByActorId = grantedByActorId;

        RaiseDomainEvent(new EmployeeAccessGrantedDomainEvent(
            id,
            serviceId,
            serviceAccountId,
            employeeId,
            accessRole,
            grantedByActorId,
            grantedAtUtc));
    }

    private AccessAssignment()
    {
        AccessRole = string.Empty;
        GrantedByActorId = string.Empty;
    }

    public Guid ServiceId { get; private set; }
    public Guid ServiceAccountId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public string AccessRole { get; private set; }
    public EmployeeAccessStatus Status { get; private set; }
    public DateTimeOffset GrantedAtUtc { get; private set; }
    public string GrantedByActorId { get; private set; }
    public DateTimeOffset? RemovedAtUtc { get; private set; }
    public string? RemovedByActorId { get; private set; }
    public string? RemovalReason { get; private set; }
    public string? OffboardingNote { get; private set; }

    public static AccessAssignment Grant(
        Guid serviceId,
        Guid serviceAccountId,
        Guid employeeId,
        string accessRole,
        string grantedByActorId,
        DateTimeOffset utcNow)
    {
        if (serviceId == Guid.Empty || serviceAccountId == Guid.Empty || employeeId == Guid.Empty)
        {
            throw new DomainException(
                "ACCESS_ASSIGNMENT_IDS_REQUIRED",
                "ServiceId, ServiceAccountId, and EmployeeId are all required.");
        }

        if (string.IsNullOrWhiteSpace(accessRole))
        {
            throw new DomainException("ACCESS_ROLE_REQUIRED", "Access role or seat scope is required.");
        }

        if (string.IsNullOrWhiteSpace(grantedByActorId))
        {
            throw new DomainException("ACTOR_REQUIRED", "Granting actor ID is required.");
        }

        return new AccessAssignment(
            Guid.CreateVersion7(),
            serviceId,
            serviceAccountId,
            employeeId,
            accessRole.Trim(),
            EmployeeAccessStatus.Active,
            utcNow,
            grantedByActorId.Trim());
    }

    public void FlagPendingOffboarding(string note)
    {
        if (Status == EmployeeAccessStatus.Removed)
        {
            return;
        }

        Status = EmployeeAccessStatus.PendingOffboarding;
        OffboardingNote = string.IsNullOrWhiteSpace(note) ? "Pending employee offboarding review." : note.Trim();
    }

    public void Remove(string reason, string removedByActorId, DateTimeOffset utcNow)
    {
        if (Status == EmployeeAccessStatus.Removed)
        {
            throw new DomainException("ACCESS_ALREADY_REMOVED", "Employee access assignment is already removed.");
        }

        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DomainException("ACCESS_REMOVAL_REASON_REQUIRED", "A reason is required to remove employee access.");
        }

        Status = EmployeeAccessStatus.Removed;
        RemovalReason = reason.Trim();
        RemovedByActorId = removedByActorId.Trim();
        RemovedAtUtc = utcNow;

        RaiseDomainEvent(new EmployeeAccessRemovedDomainEvent(
            Id,
            ServiceId,
            ServiceAccountId,
            EmployeeId,
            RemovalReason,
            RemovedByActorId,
            utcNow));
    }
}
