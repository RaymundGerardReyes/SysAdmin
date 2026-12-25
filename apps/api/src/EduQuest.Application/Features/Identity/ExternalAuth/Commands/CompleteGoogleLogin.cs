using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.ExternalAuth;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.ExternalAuth.Commands;

public sealed record CompleteGoogleLoginCommand(
    string IdToken,
    string IdempotencyKey,
    string? UserAgent)
    : IControlledCommand<GoogleLoginSessionDto>
{
    public string CommandName => "Identity.CompleteGoogleLogin";
    public string? TargetEntityType => "ApplicationUser";
}

public sealed class CompleteGoogleLoginValidator : AbstractValidator<CompleteGoogleLoginCommand>
{
    public CompleteGoogleLoginValidator()
    {
        RuleFor(x => x.IdToken).NotEmpty().MaximumLength(8192);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class CompleteGoogleLoginHandler(
    IGoogleOidcTokenValidator googleValidator,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<CompleteGoogleLoginCommand, GoogleLoginSessionDto>
{
    private static readonly TimeSpan DefaultSessionLifetime = TimeSpan.FromHours(8);

    public async Task<Result<GoogleLoginSessionDto>> HandleAsync(
        CompleteGoogleLoginCommand command,
        CancellationToken ct)
    {
        var oidc = await googleValidator.ValidateIdTokenAsync(command.IdToken, ct);
        if (!oidc.IsValid || string.IsNullOrWhiteSpace(oidc.Subject) || string.IsNullOrWhiteSpace(oidc.Email) || !oidc.EmailVerified)
        {
            return Error.Unauthorized(
                oidc.FailureCode ?? "GOOGLE_OIDC_INVALID",
                oidc.FailureReason ?? "Google ID token failed verification.");
        }

        var subjectId = GoogleSubjectId.Create(oidc.Subject);
        var user = await userRepository.GetByGoogleSubjectWithAuthAsync(subjectId, ct);

        if (user is null)
        {
            return Error.NotFound(
                "GOOGLE_IDENTITY_NOT_BOUND",
                "This Google identity has not completed first-login binding.");
        }

        var utcNow = timeProvider.GetUtcNow();
        user.BindFirstLoginGoogleSubject(subjectId, oidc.Email, utcNow);
        var session = user.IssueSession(actorContext.ClientIpAddress, command.UserAgent, DefaultSessionLifetime, utcNow);

        return new GoogleLoginSessionDto(
            SessionId: session.Id,
            UserId: user.Id,
            UserBusinessId: user.BusinessId.Value,
            Email: user.NormalizedEmail,
            ExpiresAtUtc: session.ExpiresAtUtc,
            WasFirstTimeBind: false);
    }
}
