using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Assignments;

namespace EduQuest.Application.Features.Access.Assignments.Queries.GetEmployeesByService;

public sealed record GetEmployeesByServiceQuery(
    Guid ServiceId,
    EmployeeAccessStatus? Status = null)
    : IQuery<IReadOnlyList<ServiceEmployeeAccessItemDto>>
{
    public string QueryName => "Access.GetEmployeesByService";
    public string? TargetEntityType => nameof(AccessAssignment);
    public string? TargetEntityId => ServiceId.ToString();
}
