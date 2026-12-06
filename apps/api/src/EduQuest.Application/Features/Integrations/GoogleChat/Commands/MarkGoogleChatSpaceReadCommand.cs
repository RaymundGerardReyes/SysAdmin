using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using FluentValidation;

namespace EduQuest.Application.Features.Integrations.GoogleChat;

public sealed record GoogleChatReadStateDto(string SpaceId, DateTimeOffset LastReadTimeUtc);

public sealed record MarkGoogleChatSpaceReadCommand(
    string SpaceId,
    DateTimeOffset LastReadTimeUtc,
    string IdempotencyKey)
    : IControlledCommand<GoogleChatReadStateDto>
{
    public string CommandName => "Integrations.MarkGoogleChatSpaceRead";
    public string? TargetEntityType => nameof(GoogleChatConnection);
    public string? TargetEntityId => SpaceId;
}

public sealed class MarkGoogleChatSpaceReadValidator : AbstractValidator<MarkGoogleChatSpaceReadCommand>
{
    public MarkGoogleChatSpaceReadValidator()
    {
        RuleFor(x => x.SpaceId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class MarkGoogleChatSpaceReadHandler
    : IControlledCommandHandler<MarkGoogleChatSpaceReadCommand, GoogleChatReadStateDto>
{
    public Task<Result<GoogleChatReadStateDto>> HandleAsync(
        MarkGoogleChatSpaceReadCommand command,
        CancellationToken ct) =>
        Task.FromResult(Result<GoogleChatReadStateDto>.Success(
            new GoogleChatReadStateDto(command.SpaceId, command.LastReadTimeUtc)));
}
