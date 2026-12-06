using EduQuest.Application.Abstractions.Integrations;
using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Domain.Common;
using EduQuest.Domain.Integrations.GoogleChat;
using EduQuest.Domain.Notifications.Deliveries;
using FluentValidation;

namespace EduQuest.Application.Features.Integrations.GoogleChat;

public sealed record ConnectGoogleChatInboxCommand(
    Guid ApplicationUserId,
    string GoogleSubject,
    string GoogleEmail,
    string GrantedScopes,
    ProtectedTokenBlob EncryptedAccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    ProtectedTokenBlob? EncryptedRefreshToken,
    string IdempotencyKey)
    : IControlledCommand<GoogleChatConnectionStatusDto>
{
    public string CommandName => "Integrations.ConnectGoogleChatInbox";
    public string? TargetEntityType => nameof(GoogleChatConnection);
    public string? TargetEntityId => ApplicationUserId.ToString();
}

public sealed class ConnectGoogleChatInboxValidator : AbstractValidator<ConnectGoogleChatInboxCommand>
{
    public ConnectGoogleChatInboxValidator()
    {
        RuleFor(x => x.ApplicationUserId).NotEmpty();
        RuleFor(x => x.GoogleSubject).NotEmpty().MaximumLength(256);
        RuleFor(x => x.GoogleEmail).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.GrantedScopes).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.EncryptedAccessToken).NotNull();
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class ConnectGoogleChatInboxHandler(
    IGoogleChatConnectionRepository connectionRepository,
    IGoogleChatOAuthService oauthService,
    IApplicationUserRepository userRepository,
    IEmployeeChatIdentityRepository chatIdentityRepository,
    TimeProvider timeProvider)
    : IControlledCommandHandler<ConnectGoogleChatInboxCommand, GoogleChatConnectionStatusDto>
{
    public async Task<Result<GoogleChatConnectionStatusDto>> HandleAsync(
        ConnectGoogleChatInboxCommand command,
        CancellationToken ct)
    {
        var utcNow = timeProvider.GetUtcNow();
        var existing = await connectionRepository.GetByUserIdAsync(command.ApplicationUserId, ct);

        if (existing is null)
        {
            if (command.EncryptedRefreshToken is null)
            {
                return Error.Validation(
                    "GCHAT_REFRESH_TOKEN_REQUIRED",
                    "Google did not return a refresh token. Re-consent with offline access enabled.");
            }

            existing = GoogleChatConnection.Create(
                command.ApplicationUserId,
                command.GoogleSubject,
                command.GoogleEmail,
                command.GrantedScopes,
                command.EncryptedAccessToken,
                command.AccessTokenExpiresAtUtc,
                command.EncryptedRefreshToken,
                utcNow);
            await connectionRepository.AddAsync(existing, ct);
        }
        else
        {
            existing.Reconnect(
                command.GoogleSubject,
                command.GoogleEmail,
                command.GrantedScopes,
                command.EncryptedAccessToken,
                command.AccessTokenExpiresAtUtc,
                command.EncryptedRefreshToken,
                utcNow);
        }

        await SyncEmployeeChatIdentityBestEffortAsync(command, utcNow, ct);

        var scopes = existing.GrantedScopes.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return new GoogleChatConnectionStatusDto(
            IsEnabled: oauthService.IsEnabled,
            IsConnected: true,
            Status: existing.Status.ToString(),
            GoogleEmail: existing.GoogleEmail,
            GrantedScopes: scopes,
            ConnectedAtUtc: existing.ConnectedAtUtc,
            AccessTokenExpiresAtUtc: existing.AccessTokenExpiresAtUtc);
    }

    private async Task SyncEmployeeChatIdentityBestEffortAsync(
        ConnectGoogleChatInboxCommand command,
        DateTimeOffset utcNow,
        CancellationToken ct)
    {
        var userResource = $"users/{command.GoogleSubject.Trim()}";
        if (!EmployeeChatIdentity.IsValidUserResourceName(userResource)) return;

        var appUser = await userRepository.GetByIdAsync(command.ApplicationUserId, ct);
        var employeeId = appUser?.LinkedEmployeeId
            ?? await chatIdentityRepository.FindEmployeeIdByWorkEmailAsync(command.GoogleEmail, ct);

        if (!employeeId.HasValue) return;

        var existingIdentity = await chatIdentityRepository.GetByEmployeeIdAsync(employeeId.Value, ct);
        if (existingIdentity is null)
        {
            await chatIdentityRepository.AddAsync(
                EmployeeChatIdentity.Create(employeeId.Value, userResource, null, "GoogleChatOAuth", utcNow),
                ct);
        }
    }
}
