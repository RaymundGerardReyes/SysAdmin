using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Identity.AccessControl;
using FluentValidation;

namespace EduQuest.Application.Features.Identity.AccessControl.Commands;

public sealed record DeleteResourcePolicyCommand(
    Guid PolicyId,
    string AuditReason,
    string IdempotencyKey) : IControlledCommand<Unit>
{
    public string CommandName => "Identity.DeleteResourcePolicy";
    public string? TargetEntityType => nameof(ResourcePolicy);
    public string? TargetEntityId => PolicyId.ToString();
}

public sealed class DeleteResourcePolicyValidator : AbstractValidator<DeleteResourcePolicyCommand>
{
    public DeleteResourcePolicyValidator()
    {
        RuleFor(x => x.PolicyId).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class DeleteResourcePolicyHandler(IAccessControlRepository accessControlRepository)
    : IControlledCommandHandler<DeleteResourcePolicyCommand, Unit>
{
    public async Task<Result<Unit>> HandleAsync(DeleteResourcePolicyCommand command, CancellationToken ct)
    {
        var policy = await accessControlRepository.GetResourcePolicyByIdAsync(command.PolicyId, ct);
        if (policy is null)
        {
            return Error.NotFound("RESOURCE_POLICY_NOT_FOUND", "Resource policy was not found.");
        }

        await accessControlRepository.DeleteResourcePolicyAsync(policy, ct);
        return Unit.Value;
    }
}
