using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Access.Services;
using EduQuest.Domain.Common;
using FluentValidation;

namespace EduQuest.Application.Features.Access;

public sealed record UpdateServiceCommand(
    Guid ServiceId,
    string Name,
    string Category,
    string? ProviderVendor,
    string? PortalUrl,
    ServiceStatus Status,
    string? Notes,
    long ExpectedRowVersion,
    string IdempotencyKey) : IControlledCommand<ServiceUpdatedDto>
{
    public string CommandName => "Access.UpdateService";
    public string? TargetEntityType => nameof(Service);
    public string? TargetEntityId => ServiceId.ToString();
}

public sealed record ServiceUpdatedDto(Guid Id, string Name, string Status, long RowVersion);

public sealed class UpdateServiceValidator : AbstractValidator<UpdateServiceCommand>
{
    public UpdateServiceValidator()
    {
        RuleFor(x => x.ServiceId).NotEmpty();
        RuleFor(x => x.Name).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
        RuleFor(x => x.ProviderVendor).MaximumLength(120);
        RuleFor(x => x.PortalUrl).MaximumLength(500);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.ExpectedRowVersion).GreaterThan(0);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class UpdateServiceHandler(IServiceRepository serviceRepository)
    : IControlledCommandHandler<UpdateServiceCommand, ServiceUpdatedDto>
{
    public async Task<Result<ServiceUpdatedDto>> HandleAsync(UpdateServiceCommand command, CancellationToken ct)
    {
        var service = await serviceRepository.GetByIdAsync(command.ServiceId, ct);
        if (service is null)
        {
            return Error.NotFound("SERVICE_NOT_FOUND", "Service was not found.");
        }

        if (service.RowVersion != command.ExpectedRowVersion)
        {
            return Error.Conflict("OPTIMISTIC_CONCURRENCY_CONFLICT", "Service was modified by another actor. Reload and retry.");
        }

        var prevName = service.Name;
        var prevCategory = service.Category;
        var prevVendor = service.ProviderVendor;
        var prevPortalUrl = service.PortalUrl;
        var prevStatus = service.Status;
        var prevNotes = service.Notes;

        service.UpdateDetails(
            command.Name,
            command.Category,
            command.ProviderVendor,
            command.PortalUrl,
            command.Status,
            command.Notes);

        var hasChanges =
            !string.Equals(prevName, service.Name, StringComparison.Ordinal) ||
            !string.Equals(prevCategory, service.Category, StringComparison.Ordinal) ||
            !string.Equals(prevVendor, service.ProviderVendor, StringComparison.Ordinal) ||
            !string.Equals(prevPortalUrl, service.PortalUrl, StringComparison.Ordinal) ||
            prevStatus != service.Status ||
            !string.Equals(prevNotes, service.Notes, StringComparison.Ordinal);

        return new ServiceUpdatedDto(
            service.Id,
            service.Name,
            service.Status.ToString(),
            hasChanges ? service.RowVersion + 1 : service.RowVersion);
    }
}
