using EduQuest.Application.Abstractions.Messaging;
using EduQuest.Application.Abstractions.Persistence;
using EduQuest.Application.Abstractions.Security;
using EduQuest.Domain.Common;
using EduQuest.Domain.Governance.SafeRestore;
using FluentValidation;

namespace EduQuest.Application.Features.Governance.SafeRestore.Commands;

public sealed record SafeRestoreRecordFieldsCommand(
    Guid TargetVersionId,
    long ExpectedLiveRowVersion,
    IReadOnlyCollection<string> FieldMask,
    string AuditReason,
    string IdempotencyKey,
    string? ExpectedLiveSnapshotJson = null)
    : IControlledCommand<SafeRestoreResultDto>
{
    public string CommandName => "Governance.SafeRestoreRecordFields";
    public string? TargetEntityType => "RecordVersion";
    public string? TargetEntityId => TargetVersionId.ToString();
}

public sealed record SafeRestoreResultDto(
    string EntityType,
    string EntityId,
    Guid RestoredFromVersionId,
    IReadOnlyCollection<string> RestoredFields,
    DateTimeOffset RestoredAtUtc);

public sealed class SafeRestoreRecordFieldsValidator : AbstractValidator<SafeRestoreRecordFieldsCommand>
{
    public SafeRestoreRecordFieldsValidator()
    {
        RuleFor(x => x.TargetVersionId).NotEmpty();
        RuleFor(x => x.ExpectedLiveRowVersion).GreaterThan(0);
        RuleFor(x => x.FieldMask).NotEmpty();
        RuleFor(x => x.AuditReason).NotEmpty().MinimumLength(10).MaximumLength(500);
        RuleFor(x => x.IdempotencyKey).NotEmpty().MaximumLength(128);
    }
}

public sealed class SafeRestoreRecordFieldsHandler(
    IRecordVersionRepository versionRepository,
    IEnumerable<ISafeRestoreTargetApplier> appliers,
    IUnitOfWork unitOfWork,
    ICurrentActorContext actorContext,
    TimeProvider timeProvider)
    : IControlledCommandHandler<SafeRestoreRecordFieldsCommand, SafeRestoreResultDto>
{
    public async Task<Result<SafeRestoreResultDto>> HandleAsync(
        SafeRestoreRecordFieldsCommand command,
        CancellationToken ct)
    {
        var reasonRule = new RestoreReasonRequiredRule(command.AuditReason);
        if (reasonRule.IsBroken())
        {
            throw new DomainException(reasonRule);
        }

        var mask = FieldRestoreMask.Create(command.FieldMask);

        var targetVersion = await versionRepository.GetByIdAsync(command.TargetVersionId, ct);
        if (targetVersion is null)
        {
            return Error.NotFound("RECORD_VERSION_NOT_FOUND", "Target record version snapshot was not found.");
        }

        var applier = appliers.FirstOrDefault(a =>
            string.Equals(a.EntityType, targetVersion.EntityType, StringComparison.OrdinalIgnoreCase));

        if (applier is null)
        {
            return Error.PreconditionFailed(
                "SAFE_RESTORE_UNSUPPORTED_ENTITY",
                $"Entity type '{targetVersion.EntityType}' does not support SafeRestore.");
        }

        var live = await applier.GetLiveSnapshotAsync(targetVersion.EntityId, ct);
        if (live is null)
        {
            return Error.NotFound(
                "LIVE_RECORD_NOT_FOUND",
                $"Live record '{targetVersion.EntityType}/{targetVersion.EntityId}' was not found.");
        }

        if (live.CurrentRowVersion != command.ExpectedLiveRowVersion)
        {
            return Error.Conflict(
                "SAFE_RESTORE_VERSION_DRIFT",
                "The live record changed after your diff preview. Reload the latest version diff before restoring.");
        }

        var analysis = SafeRestoreConflictAnalyzer.Analyze(
            targetVersion.SnapshotJson,
            live.SnapshotJson,
            mask,
            command.ExpectedLiveSnapshotJson);

        if (analysis.HasBlockingConflicts)
        {
            return Error.Conflict(
                "SAFE_RESTORE_FIELD_DRIFT_CONFLICT",
                "One or more selected fields drifted or are missing in the target snapshot. Re-run diff comparison.");
        }

        if (analysis.RestorableFieldValues.Count == 0)
        {
            return new SafeRestoreResultDto(
                targetVersion.EntityType,
                targetVersion.EntityId,
                targetVersion.Id,
                [],
                timeProvider.GetUtcNow());
        }

        var applied = await applier.ApplyRestoredFieldsAsync(
            targetVersion.EntityId,
            command.ExpectedLiveRowVersion,
            analysis.RestorableFieldValues,
            ct);

        if (!applied)
        {
            return Error.BusinessRule(
                "SAFE_RESTORE_FIELD_UNSUPPORTED",
                "One or more selected fields cannot be safely restored on this entity.");
        }

        var restoredAtUtc = timeProvider.GetUtcNow();
        var restoredFields = analysis.RestorableFieldValues.Keys.ToArray();

        unitOfWork.StageDomainEvent(new RecordFieldsRestoredDomainEvent(
            targetVersion.EntityType,
            targetVersion.EntityId,
            targetVersion.Id,
            restoredFields,
            command.AuditReason.Trim(),
            actorContext.ActorId,
            restoredAtUtc));

        return new SafeRestoreResultDto(
            targetVersion.EntityType,
            targetVersion.EntityId,
            targetVersion.Id,
            restoredFields,
            restoredAtUtc);
    }
}
