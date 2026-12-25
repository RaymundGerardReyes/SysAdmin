using System.Net;
using EduQuest.Application.Abstractions.Notifications;

namespace EduQuest.Infrastructure.GoogleChat;

internal static class GoogleChatHttpErrorMapper
{
    public static GoogleChatSendResult MapHttpFailure(
        HttpStatusCode statusCode,
        string? spaceName,
        bool isFindDirectMessage)
    {
        return statusCode switch
        {
            HttpStatusCode.NotFound => new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.DirectMessageNotInitialized,
                IsRetryable: false,
                SpaceName: spaceName,
                MessageResourceName: null,
                ErrorCode: isFindDirectMessage ? "CHAT_DM_NOT_INITIALIZED" : "CHAT_SPACE_NOT_FOUND",
                SafeErrorMessage: "No direct message space exists yet between the EduQuest Chat app and the employee."),
            HttpStatusCode.Forbidden => new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.Forbidden,
                IsRetryable: false,
                SpaceName: spaceName,
                MessageResourceName: null,
                ErrorCode: "GOOGLE_CHAT_FORBIDDEN",
                SafeErrorMessage: "Google Chat API rejected the request (HTTP 403). Verify app installation, chat.bot scope, and numeric user ID."),
            HttpStatusCode.Unauthorized => new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.AuthenticationFailed,
                IsRetryable: true,
                SpaceName: spaceName,
                MessageResourceName: null,
                ErrorCode: "GOOGLE_CHAT_UNAUTHORIZED",
                SafeErrorMessage: "Google Chat API authentication failed (HTTP 401)."),
            HttpStatusCode.TooManyRequests => new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.RateLimited,
                IsRetryable: true,
                SpaceName: spaceName,
                MessageResourceName: null,
                ErrorCode: "GOOGLE_CHAT_RATE_LIMITED",
                SafeErrorMessage: "Google Chat API rate limit exceeded (HTTP 429)."),
            >= HttpStatusCode.InternalServerError => new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.TransientFailure,
                IsRetryable: true,
                SpaceName: spaceName,
                MessageResourceName: null,
                ErrorCode: $"GOOGLE_CHAT_HTTP_{(int)statusCode}",
                SafeErrorMessage: $"Transient Google Chat API server error (HTTP {(int)statusCode})."),
            _ => new GoogleChatSendResult(
                GoogleChatDeliveryOutcome.Forbidden,
                IsRetryable: false,
                SpaceName: spaceName,
                MessageResourceName: null,
                ErrorCode: $"GOOGLE_CHAT_HTTP_{(int)statusCode}",
                SafeErrorMessage: $"Google Chat API rejected request with HTTP {(int)statusCode}.")
        };
    }
}
