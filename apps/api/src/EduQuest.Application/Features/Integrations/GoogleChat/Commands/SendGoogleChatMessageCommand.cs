using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using FluentValidation;

namespace EduQuest.Application.Features.Integrations.GoogleChat;

public sealed record SendGoogleChatMessageCommand(
    string SpaceId,
    GoogleChatMessageDto SentMessage,
    string IdempotencyKey)
    : IControlledCommand<GoogleChatMessageDto>
{
    public string CommandName => "Integrations.SendGoogleChatMessage";
    public string? TargetEntityType => nameof(GoogleChatConnection);
    public string? TargetEntityId => SpaceId;
}

public sealed class SendGoogleChatMessageValidator : AbstractValidator<SendGoogleChatMessageCommand>
{
    public SendGoogleChatMessageValidator()
    {
        RuleFor(x => x.SpaceId).NotEmpty().MaximumLength(128);
        RuleFor(x => x.SentMessage).NotNull();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class SendGoogleChatMessageHandler
    : IControlledCommandHandler<SendGoogleChatMessageCommand, GoogleChatMessageDto>
{
    public Task<Result<GoogleChatMessageDto>> HandleAsync(
        SendGoogleChatMessageCommand command,
        CancellationToken ct) =>
        Task.FromResult(Result<GoogleChatMessageDto>.Success(command.SentMessage));
}
