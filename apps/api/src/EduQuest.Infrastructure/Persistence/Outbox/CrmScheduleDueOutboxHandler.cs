using System.Text.Json;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Reporting.Events;

namespace EduQuest.Infrastructure.Persistence.Outbox;

public sealed class CrmScheduleDueOutboxHandler(ICrmChatDistributionGateway gateway) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string EventTypeFullName => typeof(CrmScheduleDueDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<CrmScheduleDueDomainEvent>(payloadJson, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize CrmScheduleDueDomainEvent.");

        await gateway.ExecuteScheduledAutoSendAsync(evt.ScheduleId, evt.ScheduledForUtc, correlationId, ct);
    }
}
