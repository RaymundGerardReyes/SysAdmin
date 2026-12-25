using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Access.Accounts;
using FluentValidation;

namespace EduQuest.Application.Features.Access.Accounts.Commands.CreateServiceAccount;

public sealed record CreateServiceAccountCommand(
    Guid ServiceId,
    string AccountIdentifier,
    string DisplayLabel,
    bool IsSharedAccount,
    string? CredentialVaultRef,
    string IdempotencyKey)
    : IControlledCommand<ServiceAccountCreatedDto>
{
    public string CommandName => "Access.CreateServiceAccount";
    public string? TargetEntityType => nameof(ServiceAccount);
}

public sealed record ServiceAccountCreatedDto(
    Guid Id,
    Guid ServiceId,
    string AccountIdentifier,
    string DisplayLabel,
    bool IsSharedAccount,
    string ExternalStatus,
    string VerificationStatus,
    long RowVersion);

public sealed class CreateServiceAccountValidator : AbstractValidator<CreateServiceAccountCommand>
{
    public CreateServiceAccountValidator()
    {
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.AccountIdentifier).NotEmpty().MaximumLength(256);
        RuleFor(x => x.DisplayLabel).NotEmpty().MaximumLength(150);
        RuleFor(x => x.CredentialVaultRef).MaximumLength(256);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
