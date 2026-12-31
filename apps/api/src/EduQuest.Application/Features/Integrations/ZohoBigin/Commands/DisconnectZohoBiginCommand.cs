using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.ZohoBigin;
using FluentValidation;

namespace EduQuest.Application.Features.Integrations.ZohoBigin;

public sealed record DisconnectZohoBiginCommand(string IdempotencyKey)
    : IControlledCommand<ZohoBiginDisconnectedDto>
{
    public string CommandName => "Integrations.ManageZohoBigin";
    public string? TargetEntityType => nameof(ZohoBiginConnection);
    public string? TargetEntityId => ZohoBiginConnection.SingletonKey;
}

public sealed class DisconnectZohoBiginCommandValidator : AbstractValidator<DisconnectZohoBiginCommand>
{
    public DisconnectZohoBiginCommandValidator()
    {
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class DisconnectZohoBiginCommandHandler(
    IZohoBiginConnectionRepository repository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<DisconnectZohoBiginCommand, ZohoBiginDisconnectedDto>
{
    public async Task<Result<ZohoBiginDisconnectedDto>> HandleAsync(
        DisconnectZohoBiginCommand cmd,
        CancellationToken ct)
    {
        var existing = await repository.GetSingletonAsync(ct);
        if (existing is not null && existing.Status != ZohoBiginConnectionStatus.Disconnected)
        {
            existing.Disconnect(timeProvider.GetUtcNow());
        }

        return new ZohoBiginDisconnectedDto(true);
    }
}
