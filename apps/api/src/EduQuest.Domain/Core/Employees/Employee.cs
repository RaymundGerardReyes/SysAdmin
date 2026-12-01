using EduQuest.Domain.Common;

namespace EduQuest.Domain.Core.Employees;

public sealed class Employee : AggregateRoot<Guid>
{
    private Employee(
        Guid id,
        EmployeeBusinessId businessId,
        PersonName name,
        EmailAddress workEmail,
        Guid departmentId,
        string jobTitle,
        EmploymentStatus status,
        DateOnly startDate,
        DateOnly? endDate,
        DuplicateReviewStatus duplicateReviewStatus,
        Guid? potentialDuplicateOfEmployeeId)
        : base(id)
    {
        BusinessId = businessId;
        Name = name;
        WorkEmail = workEmail;
        DepartmentId = departmentId;
        JobTitle = jobTitle;
        Status = status;
        StartDate = startDate;
        EndDate = endDate;
        DuplicateReviewStatus = duplicateReviewStatus;
        PotentialDuplicateOfEmployeeId = potentialDuplicateOfEmployeeId;
    }

    private Employee()
    {
        BusinessId = default!;
        Name = default!;
        WorkEmail = default!;
        JobTitle = string.Empty;
    }

    public EmployeeBusinessId BusinessId { get; private set; }
    public PersonName Name { get; private set; }
    public EmailAddress WorkEmail { get; private set; }
    public Guid DepartmentId { get; private set; }
    public string JobTitle { get; private set; }
    public EmploymentStatus Status { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly? EndDate { get; private set; }
    public DuplicateReviewStatus DuplicateReviewStatus { get; private set; }
    public Guid? PotentialDuplicateOfEmployeeId { get; private set; }
    public string? DuplicateResolutionNotes { get; private set; }

    public bool IsCurrentlyEmployed =>
        Status is EmploymentStatus.Active or EmploymentStatus.Probationary or EmploymentStatus.OnLeave;

    public static Employee Create(
        EmployeeBusinessId businessId,
        PersonName name,
        EmailAddress workEmail,
        Guid departmentId,
        string jobTitle,
        DateOnly startDate,
        DateOnly? endDate = null,
        EmploymentStatus initialStatus = EmploymentStatus.Active,
        DuplicateReviewStatus duplicateReviewStatus = DuplicateReviewStatus.Clear,
        Guid? potentialDuplicateOfEmployeeId = null)
    {
        if (departmentId == Guid.Empty)
        {
            throw new DomainException("EMPLOYEE_DEPARTMENT_REQUIRED", "Employee must belong to an active department.");
        }

        if (string.IsNullOrWhiteSpace(jobTitle))
        {
            throw new DomainException("EMPLOYEE_JOB_TITLE_REQUIRED", "Employee job title is required.");
        }

        CheckRule(new EmploymentEndDateAfterStartDateRule(startDate, endDate));

        return new Employee(
            Guid.CreateVersion7(),
            businessId,
            name,
            workEmail,
            departmentId,
            jobTitle.Trim(),
            initialStatus,
            startDate,
            endDate,
            duplicateReviewStatus,
            potentialDuplicateOfEmployeeId);
    }

    public void UpdateDepartment(Guid newDepartmentId)
    {
        if (newDepartmentId == Guid.Empty)
        {
            throw new DomainException("EMPLOYEE_DEPARTMENT_REQUIRED", "Target department ID is required.");
        }

        DepartmentId = newDepartmentId;
    }

    public void UpdateStatus(
        EmploymentStatus newStatus,
        DateOnly? endDate,
        string? reason,
        DateTimeOffset utcNow)
    {
        var effectiveEndDate = endDate ?? EndDate;
        CheckRule(new EmploymentEndDateAfterStartDateRule(StartDate, effectiveEndDate));

        var previousStatus = Status;
        if (previousStatus == newStatus && effectiveEndDate == EndDate)
        {
            return;
        }

        Status = newStatus;
        EndDate = effectiveEndDate;

        var requiresOffboarding = newStatus is EmploymentStatus.Terminated
            or EmploymentStatus.Resigned
            or EmploymentStatus.Inactive;

        RaiseDomainEvent(new EmployeeStatusChangedDomainEvent(
            EmployeeId: Id,
            EmployeeBusinessId: BusinessId.Value,
            PreviousStatus: previousStatus.ToString(),
            NewStatus: newStatus.ToString(),
            RequiresOffboardingReview: requiresOffboarding,
            Reason: string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            OccurredAtUtc: utcNow));
    }

    public void ResolveDuplicate(
        bool mergeIntoPrimary,
        Guid? primaryEmployeeId,
        string resolutionNotes,
        DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(resolutionNotes))
        {
            throw new DomainException("DUPLICATE_RESOLUTION_NOTES_REQUIRED", "Resolution notes are required.");
        }

        if (mergeIntoPrimary)
        {
            if (primaryEmployeeId is null || primaryEmployeeId == Guid.Empty || primaryEmployeeId == Id)
            {
                throw new DomainException(
                    "DUPLICATE_PRIMARY_EMPLOYEE_INVALID",
                    "A distinct primary employee ID is required when merging a duplicate person record.");
            }

            DuplicateReviewStatus = DuplicateReviewStatus.MergedDuplicate;
            PotentialDuplicateOfEmployeeId = primaryEmployeeId;
            DuplicateResolutionNotes = resolutionNotes.Trim();

            // Retire the merged duplicate record and emit status-changed event so linked access/login is deactivated
            UpdateStatus(EmploymentStatus.Inactive, DateOnly.FromDateTime(utcNow.UtcDateTime), $"Merged into {primaryEmployeeId}: {resolutionNotes}", utcNow);
        }
        else
        {
            DuplicateReviewStatus = DuplicateReviewStatus.ConfirmedDistinct;
            PotentialDuplicateOfEmployeeId = null;
            DuplicateResolutionNotes = resolutionNotes.Trim();
        }
    }

    /// <summary>Domain-safe restore method invoked exclusively by EmployeeSafeRestoreApplier.</summary>
    public void RestoreProfileFields(PersonName? name, string? jobTitle)
    {
        if (name is not null)
        {
            Name = name;
        }

        if (!string.IsNullOrWhiteSpace(jobTitle))
        {
            JobTitle = jobTitle.Trim();
        }
    }

    public void UpdateProfile(PersonName name, EmailAddress workEmail, string jobTitle)
    {
        if (string.IsNullOrWhiteSpace(jobTitle))
        {
            throw new DomainException("EMPLOYEE_JOB_TITLE_REQUIRED", "Employee job title is required.");
        }

        Name = name;
        WorkEmail = workEmail;
        JobTitle = jobTitle.Trim();
    }
}
