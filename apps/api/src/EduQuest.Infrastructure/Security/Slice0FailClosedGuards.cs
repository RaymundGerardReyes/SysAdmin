using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Application.Abstractions.Sheets;
using Microsoft.Extensions.Logging;

namespace EduQuest.Infrastructure.Security;

internal sealed class FailClosedSessionRevocationChecker : ISessionRevocationChecker
{
    public Task<SessionRevocationCheckResult> CheckAsync(
        string actorId,
        Guid? sessionId,
        CancellationToken ct) =>
        Task.FromResult(SessionRevocationCheckResult.Revoked(
            "SESSION_STORE_NOT_INITIALIZED",
            "Session revocation store is enabled in Slice 1 (Identity)."));
}

internal sealed class FailClosedServerAuthorizationService : IServerAuthorizationService
{
    public Task<AuthorizationDecision> AuthorizeAsync(AuthorizationRequest request, CancellationToken ct) =>
        Task.FromResult(AuthorizationDecision.Deny(
            "AUTHZ_POLICY_NOT_INITIALIZED",
            $"Operation '{request.OperationName}' is denied by default until Slice 1 RBAC/ABAC policies are wired."));
}

internal sealed class FailClosedSchemaContractDetector : ISchemaContractDetector
{
    public Task<SchemaContractGateResult> EvaluateAsync(
        string contractKey,
        string? sourceSpreadsheetId,
        CancellationToken ct) =>
        Task.FromResult(new SchemaContractGateResult(
            SchemaContractGateStatus.DriftDetected,
            "SCHEMA_CONTRACT_REGISTRY_NOT_INITIALIZED",
            $"Schema contract '{contractKey}' cannot pass until Slice 6 contract registry is active."));
}

internal sealed class Slice0AuditTrailWriter(ILogger<Slice0AuditTrailWriter> logger) : IAuditTrailWriter
{
    public Task StageSuccessAuditAsync(CommandAuditContext context, CancellationToken ct)
    {
        logger.LogInformation(
            "Slice0 audit staged for {CommandName} by {ActorId} (CorrelationId={CorrelationId})",
            context.CommandName,
            context.ActorId,
            context.CorrelationId);
        return Task.CompletedTask;
    }

    public Task RecordFailureAuditAsync(
        CommandAuditContext context,
        string resultStatus,
        string errorCode,
        string errorMessage,
        CancellationToken ct)
    {
        logger.LogWarning(
            "Slice0 failure audit {Status} for {CommandName} ({ErrorCode}) by {ActorId} (CorrelationId={CorrelationId})",
            resultStatus,
            context.CommandName,
            errorCode,
            context.ActorId,
            context.CorrelationId);
        return Task.CompletedTask;
    }
}
