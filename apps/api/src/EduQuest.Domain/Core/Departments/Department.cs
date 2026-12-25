using EduQuest.Domain.Common;

namespace EduQuest.Domain.Core.Departments;

public sealed class Department : AggregateRoot<Guid>
{
    private Department(
        Guid id,
        DepartmentBusinessId businessId,
        string name,
        string? description,
        Guid? parentDepartmentId,
        DateTimeOffset utcNow)
        : base(id)
    {
        BusinessId = businessId;
        Name = name;
        Description = description;
        ParentDepartmentId = parentDepartmentId;
        Status = DepartmentStatus.Active;

        RaiseDomainEvent(new DepartmentCreatedDomainEvent(id, businessId.Value, name, utcNow));
    }

    private Department()
    {
        BusinessId = default!;
        Name = string.Empty;
    }

    public DepartmentBusinessId BusinessId { get; private set; }
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public DepartmentStatus Status { get; private set; }
    public Guid? ParentDepartmentId { get; private set; }
    public Guid? HeadEmployeeId { get; private set; }

    public static Department Create(
        DepartmentBusinessId businessId,
        string name,
        string? description,
        Guid? parentDepartmentId,
        DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("DEPARTMENT_NAME_REQUIRED", "Department name is required.");
        }

        return new Department(
            Guid.CreateVersion7(),
            businessId,
            name.Trim(),
            string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
            parentDepartmentId,
            utcNow);
    }

    public void UpdateDetails(string name, string? description, DepartmentStatus status, Guid? parentDepartmentId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("DEPARTMENT_NAME_REQUIRED", "Department name is required.");
        }

        if (parentDepartmentId == Id)
        {
            throw new DomainException("DEPARTMENT_SELF_PARENT_INVALID", "A department cannot be its own parent.");
        }

        Name = name.Trim();
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        Status = status;
        ParentDepartmentId = parentDepartmentId;
    }

    public void AssignHead(Guid employeeId)
    {
        CheckRule(new DepartmentMustBeActiveRule(Status, "AssignDepartmentHead"));

        if (employeeId == Guid.Empty)
        {
            throw new DomainException("DEPARTMENT_HEAD_REQUIRED", "A valid employee ID is required to assign a department head.");
        }

        HeadEmployeeId = employeeId;
    }

    public void ClearHead() => HeadEmployeeId = null;

    public void EnsureActiveForAssignment(string operation) =>
        CheckRule(new DepartmentMustBeActiveRule(Status, operation));
}
