using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.Users;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.Users.Queries;

// 1. ListApplicationUsers
public sealed record ListApplicationUsersQuery(
    ApplicationUserStatus? Status = null,
    string? Search = null,
    string? Cursor = null,
    int PageSize = 25) : IQuery<CursorPage<ApplicationUserSummaryDto>>
{
    public string QueryName => "Identity.ListApplicationUsers";
}

public sealed class ListApplicationUsersValidator : AbstractValidator<ListApplicationUsersQuery>
{
    public ListApplicationUsersValidator()
    {
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Search).MaximumLength(120);
    }
}

public sealed class ListApplicationUsersHandler(IApplicationUserRepository userRepository)
    : IQueryHandler<ListApplicationUsersQuery, CursorPage<ApplicationUserSummaryDto>>
{
    public async Task<Result<CursorPage<ApplicationUserSummaryDto>>> HandleAsync(
        ListApplicationUsersQuery query,
        CancellationToken ct) =>
        await userRepository.ListAsync(query.Status, query.Search, query.Cursor, query.PageSize, ct);
}

// 2. GetApplicationUserById
public sealed record GetApplicationUserByIdQuery(Guid UserId) : IQuery<ApplicationUserDetailDto>
{
    public string QueryName => "Identity.GetApplicationUserById";
    public string? TargetEntityType => nameof(ApplicationUser);
    public string? TargetEntityId => UserId.ToString();
}

public sealed class GetApplicationUserByIdValidator : AbstractValidator<GetApplicationUserByIdQuery>
{
    public GetApplicationUserByIdValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
    }
}

public sealed class GetApplicationUserByIdHandler(IApplicationUserRepository userRepository)
    : IQueryHandler<GetApplicationUserByIdQuery, ApplicationUserDetailDto>
{
    public async Task<Result<ApplicationUserDetailDto>> HandleAsync(
        GetApplicationUserByIdQuery query,
        CancellationToken ct)
    {
        var detail = await userRepository.GetDetailByIdAsync(query.UserId, ct);
        return detail is not null
            ? detail
            : Error.NotFound("USER_NOT_FOUND", "Application user was not found.");
    }
}

// 3. ListUserSessions
public sealed record ListUserSessionsQuery(Guid UserId, bool ActiveOnly = true)
    : IQuery<IReadOnlyList<UserSessionSummaryDto>>
{
    public string QueryName => "Identity.ListUserSessions";
    public string? TargetEntityType => nameof(ApplicationUser);
    public string? TargetEntityId => UserId.ToString();
}

public sealed class ListUserSessionsValidator : AbstractValidator<ListUserSessionsQuery>
{
    public ListUserSessionsValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
    }
}

public sealed class ListUserSessionsHandler(
    IApplicationUserRepository userRepository,
    TimeProvider timeProvider)
    : IQueryHandler<ListUserSessionsQuery, IReadOnlyList<UserSessionSummaryDto>>
{
    public async Task<Result<IReadOnlyList<UserSessionSummaryDto>>> HandleAsync(
        ListUserSessionsQuery query,
        CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(query.UserId, ct);
        if (user is null)
        {
            return Error.NotFound("USER_NOT_FOUND", "Application user was not found.");
        }

        return Result<IReadOnlyList<UserSessionSummaryDto>>.Success(
            await userRepository.ListSessionsAsync(query.UserId, query.ActiveOnly, timeProvider.GetUtcNow(), ct));
    }
}
