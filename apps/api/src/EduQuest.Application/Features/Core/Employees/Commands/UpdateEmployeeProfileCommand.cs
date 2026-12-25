using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Employees;
using FluentValidation;

namespace EduQuest.Application.Features.Core.Employees.Commands;

public sealed record UpdateEmployeeProfileCommand(
    Guid EmployeeId,
    string FirstName,
    string? MiddleName,
    string LastName,
    string? Suffix,
    string WorkEmail,
    string JobTitle,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<EmployeeProfileUpdatedDto>
{
    public string CommandName => "Core.UpdateEmployeeProfile";
    public string? TargetEntityType => nameof(Employee);
    public string? TargetEntityId => EmployeeId.ToString();
}

public sealed record EmployeeProfileUpdatedDto(
    Guid Id,
    string FullName,
    string WorkEmail,
    string JobTitle,
    long RowVersion);

public sealed class UpdateEmployeeProfileValidator : AbstractValidator<UpdateEmployeeProfileCommand>
{
    public UpdateEmployeeProfileValidator()
    {
        RuleFor(x => x.EmployeeId).NotEmpty();
        RuleFor(x => x.FirstName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.MiddleName).MaximumLength(80);
        RuleFor(x => x.LastName).NotEmpty().MaximumLength(80);
        RuleFor(x => x.Suffix).MaximumLength(20);
        RuleFor(x => x.WorkEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.JobTitle).NotEmpty().MaximumLength(150);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateEmployeeProfileHandler(IEmployeeRepository employeeRepository)
    : IControlledCommandHandler<UpdateEmployeeProfileCommand, EmployeeProfileUpdatedDto>
{
    public async Task<Result<EmployeeProfileUpdatedDto>> HandleAsync(
        UpdateEmployeeProfileCommand command,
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

        var personName = PersonName.Create(command.FirstName, command.MiddleName, command.LastName, command.Suffix);
        var workEmail = EmailAddress.Create(command.WorkEmail);

        if (!string.Equals(employee.WorkEmail.Value, workEmail.Value, StringComparison.Ordinal)
            || !string.Equals(employee.Name.DerivedFullName, personName.DerivedFullName, StringComparison.OrdinalIgnoreCase))
        {
            var candidates = await employeeRepository.FindDuplicateCandidatesAsync(
                workEmail,
                personName.DuplicateBlockingKey,
                employee.Id,
                ct);
            var dupEval = DuplicatePersonDomainPolicy.Evaluate(
                personName,
                workEmail,
                candidates);

            if (dupEval.HasHardBlock)
            {
                return Error.Conflict(
                    "EMPLOYEE_DUPLICATE_CONFLICT",
                    "Another employee already uses this work email.");
            }
        }

        employee.UpdateProfile(personName, workEmail, command.JobTitle);
        return new EmployeeProfileUpdatedDto(
            employee.Id,
            employee.Name.DerivedFullName,
            employee.WorkEmail.Value,
            employee.JobTitle,
            employee.RowVersion + 1);
    }
}
