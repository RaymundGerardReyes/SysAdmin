using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Assignments.Queries.GetServicesByEmployee;

public sealed class GetServicesByEmployeeHandler(IAccessAssignmentRepository assignmentRepository)
    : IQueryHandler<GetServicesByEmployeeQuery, IReadOnlyList<EmployeeServiceAccessItemDto>>
{
    public async Task<Result<IReadOnlyList<EmployeeServiceAccessItemDto>>> HandleAsync(
        GetServicesByEmployeeQuery query,
        CancellationToken ct) =>
        Result<IReadOnlyList<EmployeeServiceAccessItemDto>>.Success(
            await assignmentRepository.GetServicesByEmployeeAsync(query.EmployeeId, query.Status, ct));
}
