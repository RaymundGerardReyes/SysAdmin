using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Common;

namespace EduQuest.Application.Behaviors;

public sealed class ContractAndQualityGateBehavior<TCommand, TResponse>(
    ISchemaContractDetector contractDetector)
    : ICommandBehavior<TCommand, TResponse>
    where TCommand : IControlledCommand<TResponse>
{
    public async Task<Result<TResponse>> HandleAsync(
        TCommand command,
        PipelineDelegate<TResponse> next,
        CancellationToken ct)
    {
        if (command is not ISchemaContractGuardedCommand guarded)
        {
            return await next();
        }

        var gate = await contractDetector.EvaluateAsync(
            guarded.ContractKey,
            guarded.SourceSpreadsheetId,
            ct);

        if (!gate.IsPassed)
        {
            return Result<TResponse>.Failure(
                Error.PreconditionFailed(
                    gate.FailureCode ?? $"SCHEMA_CONTRACT_{gate.Status.ToString().ToUpperInvariant()}",
                    gate.FailureMessage ?? "Source workbook failed schema contract or data quality safety gates."));
        }

        return await next();
    }
}
