using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Core.Departments;
using FluentValidation;

namespace EduQuest.Application.Features.Core.Departments.Queries;

public sealed record GetDepartmentByIdQuery(Guid DepartmentId) : IQuery<DepartmentDto>
{
    public string QueryName => "Core.GetDepartmentById";
    public string? TargetEntityType => nameof(Department);
    public string? TargetEntityId => DepartmentId.ToString();
}

public sealed class GetDepartmentByIdHandler(IDepartmentRepository repository)
    : IQueryHandler<GetDepartmentByIdQuery, DepartmentDto>
{
    public async Task<Result<DepartmentDto>> HandleAsync(GetDepartmentByIdQuery query, CancellationToken ct)
    {
        var dto = await repository.GetDetailByIdAsync(query.DepartmentId, ct);
        return dto is not null
            ? Result<DepartmentDto>.Success(dto)
            : Error.NotFound("DEPARTMENT_NOT_FOUND", "Department was not found.");
    }
}

public sealed record ListDepartmentsQuery(
    DepartmentStatus? Status = null,
    string? SearchTerm = null,
    string? Cursor = null,
    int Limit = 25)
    : IQuery<CursorPage<DepartmentDto>>
{
    public string QueryName => "Core.ListDepartments";
    public string? TargetEntityType => nameof(Department);
}

public sealed class ListDepartmentsValidator : AbstractValidator<ListDepartmentsQuery>
{
    public ListDepartmentsValidator() => RuleFor(x => x.Limit).InclusiveBetween(1, 100);
}

public sealed class ListDepartmentsHandler(IDepartmentRepository repository)
    : IQueryHandler<ListDepartmentsQuery, CursorPage<DepartmentDto>>
{
    public async Task<Result<CursorPage<DepartmentDto>>> HandleAsync(ListDepartmentsQuery query, CancellationToken ct) =>
        Result<CursorPage<DepartmentDto>>.Success(
            await repository.ListAsync(query.Status, query.SearchTerm, query.Cursor, query.Limit, ct));
}
