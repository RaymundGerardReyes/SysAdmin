using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Departments;
using FluentValidation;

namespace EduQuest.Application.Features.Core.Departments.Commands;

// 1. CreateDepartment
public sealed record CreateDepartmentCommand(
    string BusinessId,
    string Name,
    string? Description,
    Guid? ParentDepartmentId,
    string IdempotencyKey)
    : IControlledCommand<DepartmentCreatedDto>
{
    public string CommandName => "Core.CreateDepartment";
    public string? TargetEntityType => nameof(Department);
}

public sealed record DepartmentCreatedDto(Guid Id, string BusinessId, string Name, long RowVersion);

public sealed class CreateDepartmentValidator : AbstractValidator<CreateDepartmentCommand>
{
    public CreateDepartmentValidator()
    {
        RuleFor(x => x.BusinessId).NotEmpty().MaximumLength(32);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateDepartmentHandler(
    IDepartmentRepository departmentRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<CreateDepartmentCommand, DepartmentCreatedDto>
{
    public async Task<Result<DepartmentCreatedDto>> HandleAsync(CreateDepartmentCommand command, CancellationToken ct)
    {
        var businessId = DepartmentBusinessId.Create(command.BusinessId);
        if (await departmentRepository.ExistsByBusinessIdAsync(businessId, ct))
        {
            return Error.Conflict("DEPARTMENT_BUSINESS_ID_EXISTS", $"Department '{businessId.Value}' already exists.");
        }

        if (command.ParentDepartmentId.HasValue)
        {
            var parent = await departmentRepository.GetByIdAsync(command.ParentDepartmentId.Value, ct);
            if (parent is null)
            {
                return Error.NotFound("PARENT_DEPARTMENT_NOT_FOUND", "Specified parent department does not exist.");
            }

            parent.EnsureActiveForAssignment("CreateChildDepartment");
        }

        var department = Department.Create(
            businessId,
            command.Name,
            command.Description,
            command.ParentDepartmentId,
            timeProvider.GetUtcNow());

        await departmentRepository.AddAsync(department, ct);
        return new DepartmentCreatedDto(department.Id, department.BusinessId.Value, department.Name, department.RowVersion);
    }
}

// 2. UpdateDepartment
public sealed record UpdateDepartmentCommand(
    Guid DepartmentId,
    string Name,
    string? Description,
    DepartmentStatus Status,
    Guid? ParentDepartmentId,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<DepartmentUpdatedDto>
{
    public string CommandName => "Core.UpdateDepartment";
    public string? TargetEntityType => nameof(Department);
    public string? TargetEntityId => DepartmentId.ToString();
}

public sealed record DepartmentUpdatedDto(Guid Id, string Name, string Status, long RowVersion);

public sealed class UpdateDepartmentValidator : AbstractValidator<UpdateDepartmentCommand>
{
    public UpdateDepartmentValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Description).MaximumLength(500);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateDepartmentHandler(IDepartmentRepository departmentRepository)
    : IControlledCommandHandler<UpdateDepartmentCommand, DepartmentUpdatedDto>
{
    public async Task<Result<DepartmentUpdatedDto>> HandleAsync(UpdateDepartmentCommand command, CancellationToken ct)
    {
        var department = await departmentRepository.GetByIdAsync(command.DepartmentId, ct);
        if (department is null)
        {
            return Error.NotFound("DEPARTMENT_NOT_FOUND", "Department was not found.");
        }

        if (department.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Department was modified by another actor. Reload and retry.");
        }

        if (command.ParentDepartmentId.HasValue && command.ParentDepartmentId.Value != department.Id)
        {
            var parent = await departmentRepository.GetByIdAsync(command.ParentDepartmentId.Value, ct);
            if (parent is null)
            {
                return Error.NotFound("PARENT_DEPARTMENT_NOT_FOUND", "Specified parent department does not exist.");
            }

            if (command.ParentDepartmentId != department.ParentDepartmentId)
            {
                parent.EnsureActiveForAssignment("UpdateDepartmentParent");
            }

            var visited = new HashSet<Guid> { department.Id };
            var ancestor = parent;
            while (ancestor is not null)
            {
                if (!visited.Add(ancestor.Id))
                {
                    return Error.BusinessRule(
                        "DEPARTMENT_HIERARCHY_CYCLE",
                        "Updating the parent department would create a circular department hierarchy.");
                }

                ancestor = ancestor.ParentDepartmentId.HasValue
                    ? await departmentRepository.GetByIdAsync(ancestor.ParentDepartmentId.Value, ct)
                    : null;
            }
        }

        var normalizedName = command.Name.Trim();
        var normalizedDescription = string.IsNullOrWhiteSpace(command.Description)
            ? null
            : command.Description.Trim();
        var hasChanges =
            !string.Equals(department.Name, normalizedName, StringComparison.Ordinal) ||
            !string.Equals(department.Description, normalizedDescription, StringComparison.Ordinal) ||
            department.Status != command.Status ||
            department.ParentDepartmentId != command.ParentDepartmentId;

        department.UpdateDetails(command.Name, command.Description, command.Status, command.ParentDepartmentId);
        var resultingRowVersion = hasChanges ? department.RowVersion + 1 : department.RowVersion;

        return new DepartmentUpdatedDto(department.Id, department.Name, department.Status.ToString(), resultingRowVersion);
    }
}

// 3. AssignDepartmentHead
public sealed record AssignDepartmentHeadCommand(
    Guid DepartmentId,
    Guid HeadEmployeeId,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<DepartmentHeadAssignedDto>
{
    public string CommandName => "Core.AssignDepartmentHead";
    public string? TargetEntityType => nameof(Department);
    public string? TargetEntityId => DepartmentId.ToString();
}

public sealed record DepartmentHeadAssignedDto(Guid DepartmentId, Guid HeadEmployeeId, long RowVersion);

public sealed class AssignDepartmentHeadValidator : AbstractValidator<AssignDepartmentHeadCommand>
{
    public AssignDepartmentHeadValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.HeadEmployeeId).NotEmpty();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class AssignDepartmentHeadHandler(
    IDepartmentRepository departmentRepository,
    IEmployeeRepository employeeRepository)
    : IControlledCommandHandler<AssignDepartmentHeadCommand, DepartmentHeadAssignedDto>
{
    public async Task<Result<DepartmentHeadAssignedDto>> HandleAsync(
        AssignDepartmentHeadCommand command,
        CancellationToken ct)
    {
        var department = await departmentRepository.GetByIdAsync(command.DepartmentId, ct);
        if (department is null)
        {
            return Error.NotFound("DEPARTMENT_NOT_FOUND", "Department was not found.");
        }

        if (department.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Department was modified by another actor. Reload and retry.");
        }

        var employee = await employeeRepository.GetByIdAsync(command.HeadEmployeeId, ct);
        if (employee is null)
        {
            return Error.NotFound("EMPLOYEE_NOT_FOUND", "Designated head employee was not found.");
        }

        if (!employee.IsCurrentlyEmployed)
        {
            return Error.BusinessRule(
                "DEPARTMENT_HEAD_NOT_EMPLOYED",
                "Only an active or probationary employee can be assigned as department head.");
        }

        var hasChanges = department.HeadEmployeeId != employee.Id;
        department.AssignHead(employee.Id);
        return new DepartmentHeadAssignedDto(
            department.Id,
            employee.Id,
            hasChanges ? department.RowVersion + 1 : department.RowVersion);
    }
}

// 4. ClearDepartmentHead
public sealed record ClearDepartmentHeadCommand(
    Guid DepartmentId,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<DepartmentHeadClearedDto>
{
    public string CommandName => "Core.ClearDepartmentHead";
    public string? TargetEntityType => nameof(Department);
    public string? TargetEntityId => DepartmentId.ToString();
}

public sealed record DepartmentHeadClearedDto(Guid DepartmentId, long RowVersion);

public sealed class ClearDepartmentHeadValidator : AbstractValidator<ClearDepartmentHeadCommand>
{
    public ClearDepartmentHeadValidator()
    {
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ClearDepartmentHeadHandler(IDepartmentRepository departmentRepository)
    : IControlledCommandHandler<ClearDepartmentHeadCommand, DepartmentHeadClearedDto>
{
    public async Task<Result<DepartmentHeadClearedDto>> HandleAsync(
        ClearDepartmentHeadCommand command,
        CancellationToken ct)
    {
        var department = await departmentRepository.GetByIdAsync(command.DepartmentId, ct);
        if (department is null)
        {
            return Error.NotFound("DEPARTMENT_NOT_FOUND", "Department was not found.");
        }

        if (department.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict(
                "OPTIMISTIC_CONCURRENCY_CONFLICT",
                "Department was modified by another actor. Reload and retry.");
        }

        var hasChanges = department.HeadEmployeeId.HasValue;
        department.ClearHead();
        return new DepartmentHeadClearedDto(
            department.Id,
            hasChanges ? department.RowVersion + 1 : department.RowVersion);
    }
}
