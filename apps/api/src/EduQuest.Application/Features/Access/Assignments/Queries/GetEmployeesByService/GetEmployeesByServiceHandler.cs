using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Features.Access.Assignments.Queries.GetEmployeesByService;

public sealed class GetEmployeesByServiceHandler(IAccessAssignmentRepository assignmentRepository)
    : IQueryHandler<GetEmployeesByServiceQuery, IReadOnlyList<ServiceEmployeeAccessItemDto>>
{
    public async Task<Result<IReadOnlyList<ServiceEmployeeAccessItemDto>>> HandleAsync(
        GetEmployeesByServiceQuery query,
        CancellationToken ct) =>
        Result<IReadOnlyList<ServiceEmployeeAccessItemDto>>.Success(
            await assignmentRepository.GetEmployeesByServiceAsync(query.ServiceId, query.Status, ct));
}
