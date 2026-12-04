using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.AccessControl;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.AccessControl.Commands;

public sealed record CreateResourcePolicyCommand(
    Guid ApplicationUserId,
    string OperationCode,
    string ResourceType,
    string ResourceIdPattern,
    PolicyEffect Effect,
    string AuditReason,
    string IdempotencyKey) : IControlledCommand<ResourcePolicyDto>
{
    public string CommandName => "Identity.CreateResourcePolicy";
    public string? TargetEntityType => nameof(ResourcePolicy);
    public string? TargetEntityId => ApplicationUserId.ToString();
}

public sealed class CreateResourcePolicyValidator : AbstractValidator<CreateResourcePolicyCommand>
{
    public CreateResourcePolicyValidator()
    {
        RuleFor(x => x.ApplicationUserId).NotEmpty();
        RuleFor(x => x.OperationCode)
            .NotEmpty()
            .MaximumLength(120)
            .Must(code => code == PermissionCatalog.WildcardSuperAdmin || PermissionCatalog.KnownCodes.Contains(code))
            .WithMessage("OperationCode must be '*' or a known permission code from PermissionCatalog.");
        RuleFor(x => x.ResourceType).NotEmpty().MaximumLength(80);
        RuleFor(x => x.ResourceIdPattern).NotEmpty().MaximumLength(120);
        RuleFor(x => x.Effect).IsInEnum();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class CreateResourcePolicyHandler(
    IAccessControlRepository accessControlRepository,
    IApplicationUserRepository userRepository,
    ICurrentActorContext actorContext)
    : IControlledCommandHandler<CreateResourcePolicyCommand, ResourcePolicyDto>
{
    public async Task<Result<ResourcePolicyDto>> HandleAsync(CreateResourcePolicyCommand command, CancellationToken ct)
    {
        var user = await userRepository.GetByIdAsync(command.ApplicationUserId, ct);
        if (user is null)
        {
            return Error.NotFound("USER_NOT_FOUND", "Target application user was not found.");
        }

        var normalizedOp = command.OperationCode.Trim();
        if (command.Effect == PolicyEffect.Allow)
        {
            var actorUserId = await userRepository.ResolveActorUserIdAsync(actorContext.ActorId, actorContext.SessionId, ct);
            if (!actorUserId.HasValue)
            {
                return Error.Forbidden("AUTHZ_ACTOR_UNKNOWN", "Authenticated actor could not be resolved.");
            }

            var actorPermissions = await accessControlRepository.GetEffectivePermissionCodesForUserAsync(actorUserId.Value, ct);
            if (!actorPermissions.Contains(PermissionCatalog.WildcardSuperAdmin)
                && (normalizedOp == PermissionCatalog.WildcardSuperAdmin || !actorPermissions.Contains(normalizedOp)))
            {
                return Error.Forbidden(
                    "AUTHZ_PRIVILEGE_ESCALATION_BLOCKED",
                    $"Cannot create an Allow resource policy for '{normalizedOp}', which is not held by the current actor.");
            }
        }

        var policy = ResourcePolicy.Create(
            command.ApplicationUserId,
            normalizedOp,
            command.ResourceType,
            command.ResourceIdPattern,
            command.Effect);

        await accessControlRepository.AddResourcePolicyAsync(policy, ct);
        return new ResourcePolicyDto(
            policy.Id,
            policy.ApplicationUserId,
            policy.OperationCode,
            policy.ResourceType,
            policy.ResourceIdPattern,
            policy.Effect.ToString(),
            policy.RowVersion,
            policy.CreatedAtUtc);
    }
}
