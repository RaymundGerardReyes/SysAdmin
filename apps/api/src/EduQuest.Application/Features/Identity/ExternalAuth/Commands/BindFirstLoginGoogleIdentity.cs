using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.ExternalAuth;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.ExternalAuth.Commands;

public sealed record BindFirstLoginGoogleIdentityCommand(
    string IdToken,
    string IdempotencyKey,
    string? UserAgent)
    : IControlledCommand<GoogleLoginSessionDto>
{
    public string CommandName => "Identity.BindFirstLoginGoogleIdentity";
    public string? TargetEntityType => "ApplicationUser";
}

public sealed record GoogleLoginSessionDto(
    Guid SessionId,
    Guid UserId,
    string UserBusinessId,
    string Email,
    DateTimeOffset ExpiresAtUtc,
    bool WasFirstTimeBind);

public sealed class BindFirstLoginGoogleIdentityValidator : AbstractValidator<BindFirstLoginGoogleIdentityCommand>
{
    public BindFirstLoginGoogleIdentityValidator()
    {
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8192);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class BindFirstLoginGoogleIdentityHandler(
    IGoogleOidcTokenValidator googleValidator,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<BindFirstLoginGoogleIdentityCommand, GoogleLoginSessionDto>
{
    private static readonly TimeSpan DefaultSessionLifetime = TimeSpan.FromHours(8);

    public async Task<Result<GoogleLoginSessionDto>> HandleAsync(
        BindFirstLoginGoogleIdentityCommand command,
        CancellationToken ct)
    {
        var oidc = await googleValidator.ValidateIdTokenAsync(command.IdToken, ct);
        if (!oidc.IsValid || string.IsNullOrWhiteSpace(oidc.Subject) || string.IsNullOrWhiteSpace(oidc.Email))
        {
            return Error.Unauthorized(
                oidc.FailureCode ?? "GOOGLE_OIDC_INVALID",
                oidc.FailureReason ?? "Google ID token failed verification.");
        }

        if (!oidc.EmailVerified)
        {
            return Error.Unauthorized(
                "GOOGLE_EMAIL_UNVERIFIED",
                "Google account email must be verified before login binding.");
        }

        var subjectId = GoogleSubjectId.Create(oidc.Subject);
        var normalizedEmail = oidc.Email.Trim().ToLowerInvariant();
        var user = await userRepository.GetByNormalizedEmailWithAuthAsync(normalizedEmail, ct);

        if (user is null)
        {
            return Error.Forbidden(
                "USER_NOT_PROVISIONED",
                "No authorized EduQuest account matches this corporate Google identity.");
        }

        if (await userRepository.IsGoogleSubjectBoundToAnotherUserAsync(subjectId, user.Id, ct))
        {
            return Error.Conflict(
                "GOOGLE_SUBJECT_ALREADY_CLAIMED",
                "This Google identity is already bound to another EduQuest user.");
        }

        var utcNow = timeProvider.GetUtcNow();
        var wasFirstTimeBind = user.GoogleIdentity is null;

        // Enforces ImmutableGoogleSubjectBindingRule inside aggregate
        user.BindFirstLoginGoogleSubject(subjectId, normalizedEmail, utcNow);

        // Enforces EffectiveLoginEligibilityPolicy inside aggregate
        var session = user.IssueSession(actorContext.ClientIpAddress, command.UserAgent, DefaultSessionLifetime, utcNow);

        return new GoogleLoginSessionDto(
            SessionId: session.Id,
            UserId: user.Id,
            UserBusinessId: user.BusinessId.Value,
            Email: user.NormalizedEmail,
            ExpiresAtUtc: session.ExpiresAtUtc,
            WasFirstTimeBind: wasFirstTimeBind);
    }
}
