using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Assignments;

namespace EduQuest.Application.Features.Access.Assignments.Queries.GetServicesByEmployee;

public sealed record GetServicesByEmployeeQuery(
    Guid EmployeeId,
    EmployeeAccessStatus? Status = null)
    : IQuery<IReadOnlyList<EmployeeServiceAccessItemDto>>
{
    public string QueryName => "Access.GetServicesByEmployee";
    public string? TargetEntityType => nameof(AccessAssignment);
    public string? TargetEntityId => EmployeeId.ToString();
}
