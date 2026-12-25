namespace EduQuest.Application.Abstractions.Messaging;

public interface IControlledCommand<TResponse>
{
    /// <summary>Stable logical action identifier used in authorization, idempotency, and audit logs.</summary>
    string CommandName { get; }

    /// <summary>Client-supplied idempotency key (from Idempotency-Key header).</summary>
    string IdempotencyKey { get; }

    /// <summary>Optional business justification; required on high-privilege/governance commands.</summary>
    string? AuditReason => null;

    /// <summary>Optional target entity type for structured audit indexing.</summary>
    string? TargetEntityType => null;

    /// <summary>Optional target entity identifier for ABAC resource policy evaluation and audit indexing.</summary>
    string? TargetEntityId => null;
}

/// <summary>
/// Marker interface for migration and Google Sheets sync commands that must pass ContractAndQualityGateBehavior.
/// </summary>
public interface ISchemaContractGuardedCommand
{
    string ContractKey { get; }
    string? SourceSpreadsheetId { get; }
}
