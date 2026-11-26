using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.ExternalAuth;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.ExternalAuth.Commands;

public sealed record RebindGoogleIdentityCommand(
    Guid TargetUserId,
    string NewGoogleSubject,
    string VerifiedEmail,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<RebindGoogleIdentityResultDto>
{
    public string CommandName => "Identity.RebindGoogleIdentity";
    public string? TargetEntityType => "ApplicationUser";
    public string? TargetEntityId => TargetUserId.ToString();
}

public sealed record RebindGoogleIdentityResultDto(
    Guid UserId,
    string NewGoogleSubject,
    int RevokedSessionsCount,
    DateTimeOffset ReboundAtUtc);

public sealed class RebindGoogleIdentityValidator : AbstractValidator<RebindGoogleIdentityCommand>
{
    public RebindGoogleIdentityValidator()
    {
        RuleFor(x => x.TargetUserId).NotEmpty();
        RuleFor(x => x.NewGoogleSubject).NotEmpty().MinimumLength(6).MaximumLength(255);
        RuleFor(x => x.VerifiedEmail).NotEmpty().EmailAddress();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class RebindGoogleIdentityHandler(
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RebindGoogleIdentityCommand, RebindGoogleIdentityResultDto>
{
    public async Task<Result<RebindGoogleIdentityResultDto>> HandleAsync(
        RebindGoogleIdentityCommand command,
        CancellationToken ct)
    {
        var user = await userRepository.GetByIdWithAuthAndSessionsAsync(command.TargetUserId, ct);
        if (user is null)
        {
            return Error.NotFound("USER_NOT_FOUND", "Target application user was not found.");
        }

        var subjectId = GoogleSubjectId.Create(command.NewGoogleSubject);
        if (await userRepository.IsGoogleSubjectBoundToAnotherUserAsync(subjectId, user.Id, ct))
        {
            return Error.Conflict(
                "GOOGLE_SUBJECT_ALREADY_CLAIMED",
                "The target Google subject is already bound to another EduQuest user.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var activeCountBefore = user.Sessions.Count(s => s.IsActiveAt(utcNow));

        user.RebindGoogleSubject(subjectId, command.VerifiedEmail, command.AuditReason, actorContext.ActorId, utcNow);

        return new RebindGoogleIdentityResultDto(
            UserId: user.Id,
            NewGoogleSubject: subjectId.Value,
            RevokedSessionsCount: activeCountBefore,
            ReboundAtUtc: utcNow);
    }
}
