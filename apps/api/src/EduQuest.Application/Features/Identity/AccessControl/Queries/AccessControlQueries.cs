using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.AccessControl.Queries;

public sealed record ListRolesQuery : IQuery<IReadOnlyList<RoleSummaryDto>>
{
    public string QueryName => "Identity.ListRoles";
}

public sealed class ListRolesHandler(IAccessControlRepository accessControlRepository)
    : IQueryHandler<ListRolesQuery, IReadOnlyList<RoleSummaryDto>>
{
    public async Task<Result<IReadOnlyList<RoleSummaryDto>>> HandleAsync(ListRolesQuery query, CancellationToken ct) =>
        Result<IReadOnlyList<RoleSummaryDto>>.Success(await accessControlRepository.ListRolesAsync(ct));
}

public sealed record ListPermissionsQuery(string? Module = null) : IQuery<IReadOnlyList<PermissionSummaryDto>>
{
    public string QueryName => "Identity.ListPermissions";
}

public sealed class ListPermissionsValidator : AbstractValidator<ListPermissionsQuery>
{
    public ListPermissionsValidator()
    {
        RuleFor(x => x.Module).MaximumLength(80);
    }
}

public sealed class ListPermissionsHandler(IAccessControlRepository accessControlRepository)
    : IQueryHandler<ListPermissionsQuery, IReadOnlyList<PermissionSummaryDto>>
{
    public async Task<Result<IReadOnlyList<PermissionSummaryDto>>> HandleAsync(
        ListPermissionsQuery query,
        CancellationToken ct) =>
        Result<IReadOnlyList<PermissionSummaryDto>>.Success(
            await accessControlRepository.ListPermissionsAsync(query.Module, ct));
}

public sealed record ListResourcePoliciesQuery(
    Guid? UserId = null,
    string? ResourceType = null,
    string? Cursor = null,
    int PageSize = 25) : IQuery<CursorPage<ResourcePolicyDto>>
{
    public string QueryName => "Identity.ListResourcePolicies";
}

public sealed class ListResourcePoliciesValidator : AbstractValidator<ListResourcePoliciesQuery>
{
    public ListResourcePoliciesValidator()
    {
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.ResourceType).MaximumLength(80);
    }
}

public sealed class ListResourcePoliciesHandler(IAccessControlRepository accessControlRepository)
    : IQueryHandler<ListResourcePoliciesQuery, CursorPage<ResourcePolicyDto>>
{
    public async Task<Result<CursorPage<ResourcePolicyDto>>> HandleAsync(
        ListResourcePoliciesQuery query,
        CancellationToken ct) =>
        await accessControlRepository.ListResourcePoliciesAsync(
            query.UserId,
            query.ResourceType,
            query.Cursor,
            query.PageSize,
            ct);
}
