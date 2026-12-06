using System.Text.Json;
using EduQuest.Domain.Access.Accounts;
using EduQuest.Domain.Notifications.Deliveries;
using EduQuest.Domain.Notifications.Rules;
using EduQuest.Infrastructure.Persistence.Context;

namespace EduQuest.Infrastructure.Persistence.Outbox;

public sealed class ServiceAccountCredentialRotatedOutboxHandler(EduQuestDbContext dbContext) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string EventTypeFullName => typeof(ServiceAccountCredentialRefRotatedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<ServiceAccountCredentialRefRotatedDomainEvent>(payloadJson, JsonOptions);
        if (evt is null) return;

        await OutboxNotificationDispatcher.DispatchAsync(
            dbContext,
            NotificationTriggerType.ServiceAccountCredentialRotated,
            "RULE-SA-VAULT-ROTATED",
            NotificationSeverity.Warning,
            "*",
            nameof(ServiceAccount),
            evt.ServiceAccountId.ToString(),
            evt.EventId,
            $"Service Account Vault Reference Updated: {evt.AccountIdentifier}",
            $"Vault reference for '{evt.AccountIdentifier}' was updated by {evt.RotatedByActorId}. Pending releases referencing the prior pointer were invalidated; re-issue credential releases for affected staff if the underlying vault secret rotated.",
            $"/access/services/{evt.ServiceId}/accounts",
            evt.OccurredAtUtc,
            ct);
    }
}
