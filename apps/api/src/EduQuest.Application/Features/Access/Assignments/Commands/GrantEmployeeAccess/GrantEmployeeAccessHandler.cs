using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Assignments.Commands.GrantEmployeeAccess;

public sealed class GrantEmployeeAccessHandler(
    IServiceRepository serviceRepository,
    IServiceAccountRepository accountRepository,
    IEmployeeRepository employeeRepository,
    IAccessAssignmentRepository assignmentRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<GrantEmployeeAccessCommand, EmployeeAccessGrantedDto>
{
    public async Task<Result<EmployeeAccessGrantedDto>> HandleAsync(
        GrantEmployeeAccessCommand command,
        CancellationToken ct)
    {
        var account = await accountRepository.GetByIdAsync(command.ServiceAccountId, ct);
        if (account is null)
        {
            return Error.NotFound("SERVICE_ACCOUNT_NOT_FOUND", "Service account was not found.");
        }

        if (account.ExternalStatus is ExternalAccountStatus.Suspended or ExternalAccountStatus.Deactivated)
        {
            return Error.BusinessRule(
                "SERVICE_ACCOUNT_NOT_ACTIVE",
                $"Cannot grant employee access on ServiceAccount '{account.AccountIdentifier.Value}' because its status is '{account.ExternalStatus}'.");
        }

        var service = await serviceRepository.GetByIdAsync(account.ServiceId, ct);
        if (service is null)
        {
            return Error.NotFound("SERVICE_NOT_FOUND", "Parent service was not found.");
        }

        service.EnsureActiveForProvisioning("GrantEmployeeAccess");

        var employee = await employeeRepository.GetByIdAsync(command.EmployeeId, ct);
        if (employee is null)
        {
            return Error.NotFound("EMPLOYEE_NOT_FOUND", "Target employee was not found.");
        }

        if (!employee.IsCurrentlyEmployed)
        {
            return Error.BusinessRule(
                "EMPLOYEE_NOT_ELIGIBLE_FOR_ACCESS",
                $"Employee '{employee.BusinessId.Value}' with status '{employee.Status}' cannot receive new access assignments.");
        }

        if (await assignmentRepository.ExistsActiveAssignmentAsync(account.Id, employee.Id, ct))
        {
            return Error.Conflict(
                "ACCESS_ASSIGNMENT_ALREADY_ACTIVE",
                $"Employee '{employee.BusinessId.Value}' already holds an active assignment on account '{account.AccountIdentifier.Value}'.");
        }

        var assignment = AccessAssignment.Grant(
            service.Id,
            account.Id,
            employee.Id,
            command.AccessRole,
            actorContext.ActorId,
            timeProvider.GetUtcNow());

        await assignmentRepository.AddAsync(assignment, ct);

        return new EmployeeAccessGrantedDto(
            assignment.Id,
            assignment.ServiceId,
            assignment.ServiceAccountId,
            assignment.EmployeeId,
            assignment.AccessRole,
            assignment.Status.ToString(),
            assignment.RowVersion);
    }
}
