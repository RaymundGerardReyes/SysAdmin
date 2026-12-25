using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Access.Credentials;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Access.Credentials.Commands;

public sealed record RevokeCredentialReleaseCommand(
    Guid ReleaseId,
    string AuditReason,
    string IdempotencyKey)
    : IControlledCommand<CredentialReleaseRevokedDto>
{
    public string CommandName => "Access.RevokeCredentialRelease";
    public string? TargetEntityType => nameof(CredentialRelease);
    public string? TargetEntityId => ReleaseId.ToString();
}

public sealed record CredentialReleaseRevokedDto(
    Guid ReleaseId,
    string LifecycleStatus,
    DateTimeOffset? RevokedAtUtc);

public sealed class RevokeCredentialReleaseValidator : AbstractValidator<RevokeCredentialReleaseCommand>
{
    public RevokeCredentialReleaseValidator()
    {
        RuleFor(x => x.ReleaseId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class RevokeCredentialReleaseHandler(
    ICredentialReleaseRepository releaseRepository,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<RevokeCredentialReleaseCommand, CredentialReleaseRevokedDto>
{
    public async Task<Result<CredentialReleaseRevokedDto>> HandleAsync(
        RevokeCredentialReleaseCommand command,
        CancellationToken ct)
    {
        var release = await releaseRepository.GetByIdAsync(command.ReleaseId, ct);
        if (release is null)
        {
            return Error.NotFound("CREDENTIAL_RELEASE_NOT_FOUND", "Credential release was not found.");
        }

        if (release.IsConsumed)
        {
            return Error.Conflict(
                "CREDENTIAL_RELEASE_ALREADY_CONSUMED",
                "Credential release has already been redeemed and cannot be revoked.");
        }

        var utcNow = timeProvider.GetUtcNow();
        release.Revoke(command.AuditReason, actorContext.ActorId, utcNow);

        return new CredentialReleaseRevokedDto(
            release.Id,
            release.GetLifecycleStatus(utcNow),
            release.RevokedAtUtc);
    }
}
