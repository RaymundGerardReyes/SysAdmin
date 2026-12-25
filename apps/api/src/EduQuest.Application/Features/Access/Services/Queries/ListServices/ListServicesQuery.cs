using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Access.Services.Queries.ListServices;

public sealed record ListServicesQuery(
    ServiceStatus? Status = null,
    string? SearchTerm = null,
    string? Cursor = null,
    int Limit = 25)
    : IQuery<CursorPage<ServiceDto>>
{
    public string QueryName => "Access.ListServices";
    public string? TargetEntityType => nameof(Service);
}

public sealed class ListServicesValidator : AbstractValidator<ListServicesQuery>
{
    public ListServicesValidator() => RuleFor(x => x.Limit).InclusiveBetween(1, 100);
}

public sealed class ListServicesHandler(IServiceRepository serviceRepository)
    : IQueryHandler<ListServicesQuery, CursorPage<ServiceDto>>
{
    public async Task<Result<CursorPage<ServiceDto>>> HandleAsync(ListServicesQuery query, CancellationToken ct) =>
        Result<CursorPage<ServiceDto>>.Success(
            await serviceRepository.ListAsync(query.Status, query.SearchTerm, query.Cursor, query.Limit, ct));
}
