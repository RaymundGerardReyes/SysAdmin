using System.Text.Json;
using EduQuest.Domain.Access.Assignments;
using EduQuest.Domain.Core.Employees;
using EduQuest.Infrastructure.Persistence.Context;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.Persistence.Outbox;

/// <summary>
/// Second cross-context consumer bridging Core -> Access via outbox.outbox_messages.
/// Automatically flags all active AccessAssignment rows as PendingOffboarding on termination/resignation/inactivation.
/// </summary>
public sealed class EmployeeOffboardingAccessFlagHandler(
    EduQuestDbContext dbContext,
    ILogger<EmployeeOffboardingAccessFlagHandler> logger)
    : IOutboxEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string EventTypeFullName => typeof(EmployeeStatusChangedDomainEvent).FullName!;

    public async Task HandleAsync(string payloadJson, string correlationId, CancellationToken ct)
    {
        var evt = JsonSerializer.Deserialize<EmployeeStatusChangedDomainEvent>(payloadJson, JsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize EmployeeStatusChangedDomainEvent.");

        if (!evt.RequiresOffboardingReview)
        {
            return;
        }

        var activeAssignments = await dbContext.AccessAssignments
            .Where(a => a.EmployeeId == evt.EmployeeId && a.Status == EmployeeAccessStatus.Active)
            .ToListAsync(ct);

        if (activeAssignments.Count == 0)
        {
            return;
        }

        var note = $"Pending offboarding review triggered by Employee '{evt.EmployeeBusinessId}' transition to '{evt.NewStatus}'.";
        foreach (var assignment in activeAssignments)
        {
            assignment.FlagPendingOffboarding(note);
        }

        await dbContext.SaveChangesAsync(ct);

        logger.LogWarning(
            "Flagged {Count} active access assignment(s) as PendingOffboarding for Employee {EmployeeBusinessId} (CorrelationId={CorrelationId})",
            activeAssignments.Count,
            evt.EmployeeBusinessId,
            correlationId);
    }
}
