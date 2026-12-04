using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Departments;
using FluentValidation;

namespace EduQuest.Application.Features.Core.Departments.Commands;

// 1. AssignDepartmentHead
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

// 2. ClearDepartmentHead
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
