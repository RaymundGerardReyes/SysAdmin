using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Assignments.Commands.RemoveEmployeeAccess;

public sealed class RemoveEmployeeAccessHandler(
    IAccessAssignmentRepository assignmentRepository,
    ICredentialReleaseRepository credentialReleaseRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RemoveEmployeeAccessCommand, EmployeeAccessRemovedDto>
{
    public async Task<Result<EmployeeAccessRemovedDto>> HandleAsync(
        RemoveEmployeeAccessCommand command,
        CancellationToken ct)
    {
        var assignment = await assignmentRepository.GetByIdAsync(command.AssignmentId, ct);
        if (assignment is null)
        {
            return Error.NotFound("ACCESS_ASSIGNMENT_NOT_FOUND", "Access assignment was not found.");
        }

        if (assignment.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Access assignment modified by another actor. Reload and retry.");
        }

        var utcNow = timeProvider.GetUtcNow();
        assignment.Remove(command.AuditReason, actorContext.ActorId, utcNow);
        await credentialReleaseRepository.RevokePendingByAssignmentAsync(
            assignment.Id,
            $"Access assignment removed: {command.AuditReason}",
            actorContext.ActorId,
            utcNow,
            ct);

        return new EmployeeAccessRemovedDto(
            assignment.Id,
            assignment.ServiceId,
            assignment.ServiceAccountId,
            assignment.EmployeeId,
            assignment.Status.ToString(),
            assignment.RowVersion + 1);
    }
}
