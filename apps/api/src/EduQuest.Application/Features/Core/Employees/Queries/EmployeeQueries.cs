using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Employees;
using FluentValidation;

namespace EduQuest.Application.Features.Core.Employees.Queries;

public sealed record ListEmployeesQuery(
    Guid? DepartmentId = null,
    EmploymentStatus? Status = null,
    DuplicateReviewStatus? DuplicateStatus = null,
    string? SearchTerm = null,
    string? Cursor = null,
    int Limit = 25)
    : IQuery<CursorPage<EmployeeListItemDto>>
{
    public string QueryName => "Core.ListEmployees";
    public string? TargetEntityType => nameof(Employee);
}

public sealed class ListEmployeesValidator : AbstractValidator<ListEmployeesQuery>
{
    public ListEmployeesValidator() => RuleFor(x => x.Limit).InclusiveBetween(1, 100);
}

public sealed class ListEmployeesHandler(IEmployeeRepository repository)
    : IQueryHandler<ListEmployeesQuery, CursorPage<EmployeeListItemDto>>
{
    public async Task<Result<CursorPage<EmployeeListItemDto>>> HandleAsync(ListEmployeesQuery query, CancellationToken ct) =>
        Result<CursorPage<EmployeeListItemDto>>.Success(
            await repository.ListAsync(
                query.DepartmentId,
                query.Status,
                query.DuplicateStatus,
                query.SearchTerm,
                query.Cursor,
                query.Limit,
                ct));
}

public sealed record GetEmployee360ProfileQuery(Guid EmployeeId) : IQuery<Employee360ProfileDto>
{
    public string QueryName => "Core.GetEmployee360Profile";
    public string? TargetEntityType => nameof(Employee);
    public string? TargetEntityId => EmployeeId.ToString();
}

public sealed class GetEmployee360ProfileHandler(
    IEmployeeRepository repository,
    TimeProvider timeProvider)
    : IQueryHandler<GetEmployee360ProfileQuery, Employee360ProfileDto>
{
    public async Task<Result<Employee360ProfileDto>> HandleAsync(
        GetEmployee360ProfileQuery query,
        CancellationToken ct)
    {
        var profile = await repository.GetEmployee360ProfileAsync(query.EmployeeId, timeProvider.GetUtcNow(), ct);
        return profile is not null
            ? Result<Employee360ProfileDto>.Success(profile)
            : Error.NotFound("EMPLOYEE_NOT_FOUND", "Employee profile was not found.");
    }
}
