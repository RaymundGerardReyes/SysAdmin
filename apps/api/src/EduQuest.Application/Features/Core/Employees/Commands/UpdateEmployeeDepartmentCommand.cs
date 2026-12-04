using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Employees;
using FluentValidation;

namespace EduQuest.Application.Features.Core.Employees.Commands;

public sealed record UpdateEmployeeDepartmentCommand(
    Guid EmployeeId,
    Guid NewDepartmentId,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<EmployeeDepartmentUpdatedDto>
{
    public string CommandName => "Core.UpdateEmployeeDepartment";
    public string? TargetEntityType => nameof(Employee);
    public string? TargetEntityId => EmployeeId.ToString();
}

public sealed record EmployeeDepartmentUpdatedDto(Guid EmployeeId, Guid DepartmentId, long RowVersion);

public sealed class UpdateEmployeeDepartmentValidator : AbstractValidator<UpdateEmployeeDepartmentCommand>
{
    public UpdateEmployeeDepartmentValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.NewDepartmentId).NotEmpty();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateEmployeeDepartmentHandler(
    IEmployeeRepository employeeRepository,
    IDepartmentRepository departmentRepository)
    : IControlledCommandHandler<UpdateEmployeeDepartmentCommand, EmployeeDepartmentUpdatedDto>
{
    public async Task<Result<EmployeeDepartmentUpdatedDto>> HandleAsync(
        UpdateEmployeeDepartmentCommand command,
        CancellationToken ct)
    {
        var employee = await employeeRepository.GetByIdAsync(command.EmployeeId, ct);
        if (employee is null)
        {
            return Error.NotFound("EMPLOYEE_NOT_FOUND", "Employee was not found.");
        }

        if (employee.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Employee record changed. Reload and retry.");
        }

        var department = await departmentRepository.GetByIdAsync(command.NewDepartmentId, ct);
        if (department is null)
        {
            return Error.NotFound("DEPARTMENT_NOT_FOUND", "Target department does not exist.");
        }

        department.EnsureActiveForAssignment("UpdateEmployeeDepartment");
        employee.UpdateDepartment(department.Id);

        return new EmployeeDepartmentUpdatedDto(employee.Id, department.Id, employee.RowVersion + 1);
    }
}
