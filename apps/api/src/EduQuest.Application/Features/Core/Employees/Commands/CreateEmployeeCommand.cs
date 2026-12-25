using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Employees;
using FluentValidation;

namespace EduQuest.Application.Features.Core.Employees.Commands;

public sealed record CreateEmployeeCommand(
    string? BusinessId,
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
        RuleFor(x => x.BusinessId).MaximumLength(32).When(x => !string.IsNullOrWhiteSpace(x.BusinessId));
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
        var businessId = string.IsNullOrWhiteSpace(command.BusinessId)
            ? await employeeRepository.NextBusinessIdAsync(ct)
            : EmployeeBusinessId.Create(command.BusinessId);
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
