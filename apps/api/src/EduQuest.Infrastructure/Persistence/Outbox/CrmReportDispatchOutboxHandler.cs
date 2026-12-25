using System.Text.Json;
using EduQuest.Application.Abstractions.Reporting;
using EduQuest.Domain.Reporting.Events;

namespace EduQuest.Infrastructure.Persistence.Outbox;

public sealed class CrmReportDispatchOutboxHandler(ICrmChatDistributionGateway gateway) : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string EventTypeFullName => typeof(CrmReportDispatchRequestedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<CrmReportDispatchRequestedDomainEvent>(payloadJson, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize CrmReportDispatchRequestedDomainEvent.");

        await gateway.DispatchDeliveryToGoogleChatAsync(evt.DeliveryId, correlationId, ct);
    }
}
