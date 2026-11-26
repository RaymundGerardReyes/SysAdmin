using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Employees;
using FluentValidation;

namespace EduQuest.Application.Features.Core.Employees.Commands;

// 1. CreateEmployee
public sealed record CreateEmployeeCommand(
    string BusinessId,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? Suffix,
    string WorkEmail,
    Guid DepartmentId,
    string JobTitle,
    DateOnly StartDate,
    DateOnly? EndDate,
    EmploymentStatus InitialStatus,
    string IdempotencyKey)
    : IControlledCommand<EmployeeCreatedDto>
{
    public string CommandName => "Core.CreateEmployee";
    public string? TargetEntityType => nameof(Employee);
}

public sealed record EmployeeCreatedDto(
    Guid Id,
    string BusinessId,
    string DerivedFullName,
    string DuplicateReviewStatus,
    Guid? PotentialDuplicateOfEmployeeId,
    long RowVersion);

public sealed class CreateEmployeeValidator : AbstractValidator<CreateEmployeeCommand>
{
    public CreateEmployeeValidator()
    {
        RuleFor(x => x.BusinessId).NotEmpty().MaximumLength(32);
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(100);
        RuleFor(x => x.WorkEmail).NotEmpty().EmailAddress().MaximumLength(320);
        RuleFor(x => x.DepartmentId).NotEmpty();
        RuleFor(x => x.JobTitle).NotEmpty().MaximumLength(150);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateEmployeeHandler(
    IEmployeeRepository employeeRepository,
    IDepartmentRepository departmentRepository)
    : IControlledCommandHandler<CreateEmployeeCommand, EmployeeCreatedDto>
{
    public async Task<Result<EmployeeCreatedDto>> HandleAsync(CreateEmployeeCommand command, CancellationToken ct)
    {
        var businessId = EmployeeBusinessId.Create(command.BusinessId);
        if (await employeeRepository.ExistsByBusinessIdAsync(businessId, ct))
        {
            return Error.Conflict("EMPLOYEE_BUSINESS_ID_EXISTS", $"Employee '{businessId.Value}' already exists.");
        }

        var department = await departmentRepository.GetByIdAsync(command.DepartmentId, ct);
        if (department is null)
        {
            return Error.NotFound("DEPARTMENT_NOT_FOUND", "Target department does not exist.");
        }

        department.EnsureActiveForAssignment("CreateEmployee");

        var personName = PersonName.Create(command.FirstName, command.MiddleName, command.LastName, command.Suffix);
        var email = EmailAddress.Create(command.WorkEmail);

        var candidates = await employeeRepository.FindDuplicateCandidatesAsync(
            email,
            personName.DuplicateBlockingKey,
            excludedEmployeeId: null,
            ct);

        var dupEvaluation = DuplicatePersonDomainPolicy.Evaluate(personName, email, candidates);
        if (dupEvaluation.HasHardBlock)
        {
            return Error.Conflict(
                "EMPLOYEE_EMAIL_ALREADY_EXISTS",
                $"Work email '{email.Value}' is already assigned to employee '{dupEvaluation.Matches[0].EmployeeBusinessId}'.");
        }

        var dupStatus = dupEvaluation.RequiresReview
            ? DuplicateReviewStatus.PendingReview
            : DuplicateReviewStatus.Clear;
        Guid? matchedId = dupEvaluation.RequiresReview ? dupEvaluation.Matches[0].EmployeeId : null;

        var employee = Employee.Create(
            businessId,
            personName,
            email,
            department.Id,
            command.JobTitle,
            command.StartDate,
            command.EndDate,
            command.InitialStatus,
            dupStatus,
            matchedId);

        await employeeRepository.AddAsync(employee, ct);

        return new EmployeeCreatedDto(
            employee.Id,
            employee.BusinessId.Value,
            employee.Name.DerivedFullName,
            employee.DuplicateReviewStatus.ToString(),
            employee.PotentialDuplicateOfEmployeeId,
            employee.RowVersion);
    }
}

// 2. UpdateEmployeeDepartment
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

// 3. UpdateEmployeeStatus (emits EmployeeStatusChangedDomainEvent -> Outbox -> Identity offboarding sync)
public sealed record UpdateEmployeeStatusCommand(
    Guid EmployeeId,
    EmploymentStatus NewStatus,
    DateOnly? EndDate,
    string AuditReason,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<EmployeeStatusUpdatedDto>
{
    public string CommandName => "Core.UpdateEmployeeStatus";
    public string? TargetEntityType => nameof(Employee);
    public string? TargetEntityId => EmployeeId.ToString();
}

public sealed record EmployeeStatusUpdatedDto(Guid EmployeeId, string NewStatus, DateOnly? EndDate, long RowVersion);

public sealed class UpdateEmployeeStatusValidator : AbstractValidator<UpdateEmployeeStatusCommand>
{
    public UpdateEmployeeStatusValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(5).MaximumLength(500);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateEmployeeStatusHandler(
    IEmployeeRepository employeeRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<UpdateEmployeeStatusCommand, EmployeeStatusUpdatedDto>
{
    public async Task<Result<EmployeeStatusUpdatedDto>> HandleAsync(
        UpdateEmployeeStatusCommand command,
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

        employee.UpdateStatus(command.NewStatus, command.EndDate, command.AuditReason, timeProvider.GetUtcNow());

        return new EmployeeStatusUpdatedDto(
            employee.Id,
            employee.Status.ToString(),
            employee.EndDate,
            employee.RowVersion + 1);
    }
}

// 4. ResolveDuplicatePerson
public sealed record ResolveDuplicatePersonCommand(
    Guid EmployeeId,
    bool MergeIntoPrimary,
    Guid? PrimaryEmployeeId,
    string AuditReason,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<DuplicatePersonResolvedDto>
{
    public string CommandName => "Core.ResolveDuplicatePerson";
    public string? TargetEntityType => nameof(Employee);
    public string? TargetEntityId => EmployeeId.ToString();
}

public sealed record DuplicatePersonResolvedDto(
    Guid EmployeeId,
    string DuplicateReviewStatus,
    string EmploymentStatus,
    long RowVersion);

public sealed class ResolveDuplicatePersonValidator : AbstractValidator<ResolveDuplicatePersonCommand>
{
    public ResolveDuplicatePersonValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ResolveDuplicatePersonHandler(
    IEmployeeRepository employeeRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ResolveDuplicatePersonCommand, DuplicatePersonResolvedDto>
{
    public async Task<Result<DuplicatePersonResolvedDto>> HandleAsync(
        ResolveDuplicatePersonCommand command,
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

        if (command.MergeIntoPrimary && command.PrimaryEmployeeId.HasValue)
        {
            var primary = await employeeRepository.GetByIdAsync(command.PrimaryEmployeeId.Value, ct);
            if (primary is null)
            {
                return Error.NotFound("PRIMARY_EMPLOYEE_NOT_FOUND", "Primary employee record was not found.");
            }
        }

        employee.ResolveDuplicate(
            command.MergeIntoPrimary,
            command.PrimaryEmployeeId,
            command.AuditReason,
            timeProvider.GetUtcNow());

        return new DuplicatePersonResolvedDto(
            employee.Id,
            employee.DuplicateReviewStatus.ToString(),
            employee.Status.ToString(),
            employee.RowVersion + 1);
    }
}
