using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Access.Accounts;
using FluentValidation;

namespace EduQuest.Application.Features.Access.Accounts.Commands.UpdateExternalAccountStatus;

public sealed record UpdateExternalAccountStatusCommand(
    Guid ServiceAccountId,
    ExternalAccountStatus NewStatus,
    string? AuditReason,
    long ExpectedRowVersion,
    string IdempotencyKey)
    : IControlledCommand<ExternalAccountStatusUpdatedDto>
{
    public string CommandName => "Access.UpdateExternalAccountStatus";
    public string? TargetEntityType => nameof(ServiceAccount);
    public string? TargetEntityId => ServiceAccountId.ToString();
}

public sealed record ExternalAccountStatusUpdatedDto(
    Guid ServiceAccountId,
    string ExternalStatus,
    bool IsSharedAccount,
    long RowVersion);

public sealed class UpdateExternalAccountStatusValidator : AbstractValidator<UpdateExternalAccountStatusCommand>
{
    public UpdateExternalAccountStatusValidator()
    {
        RuleFor(x => x.ServiceAccountId).NotEmpty();
        RuleFor(x => x.AuditReason).MaximumLength(500);
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
