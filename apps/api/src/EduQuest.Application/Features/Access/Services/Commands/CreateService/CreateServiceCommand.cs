using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Access.Services;
using FluentValidation;

namespace EduQuest.Application.Features.Access.Services.Commands.CreateService;

public sealed record CreateServiceCommand(
    string? BusinessId,
    string Name,
    string Category,
    string? ProviderVendor,
    string? PortalUrl,
    string? Notes,
    string IdempotencyKey)
    : IControlledCommand<ServiceCreatedDto>
{
    public string CommandName => "Access.CreateService";
    public string? TargetEntityType => nameof(Service);
}

public sealed record ServiceCreatedDto(
    Guid Id,
    string BusinessId,
    string Name,
    string Status,
    long RowVersion,
    string CreatedByActorId = "",
    string CreatedByDisplayName = "",
    DateTimeOffset? CreatedAtUtc = null);

public sealed class CreateServiceValidator : AbstractValidator<CreateServiceCommand>
{
    public CreateServiceValidator()
    {
        RuleFor(x => x.BusinessId).MaximumLength(32).When(x => !string.IsNullOrWhiteSpace(x.BusinessId));
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(80);
        RuleFor(x => x.ProviderVendor).MaximumLength(150);
        RuleFor(x => x.PortalUrl).MaximumLength(500);
        RuleFor(x => x.Notes).MaximumLength(1000);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}
