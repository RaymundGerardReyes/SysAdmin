using EduQuest.Domain.Common;

namespace EduQuest.Domain.Migration.Quality;

public sealed class DataQualityException : AggregateRoot<Guid>
{
    private DataQualityException(
        Guid id,
        Guid? migrationRunId,
        string ruleCode,
        string severity,
        string sourceSheetName,
        int sourceRowNumber,
        string? sourceBusinessKey,
        string fieldName,
        string description,
        bool isBlocking,
        QualityDisposition disposition)
        : base(id)
    {
        MigrationRunId = migrationRunId;
        RuleCode = ruleCode;
        Severity = severity;
        SourceSheetName = sourceSheetName;
        SourceRowNumber = sourceRowNumber;
        SourceBusinessKey = sourceBusinessKey;
        FieldName = fieldName;
        Description = description;
        IsBlocking = isBlocking;
        Disposition = disposition;
    }

    private DataQualityException()
    {
        RuleCode = string.Empty;
        Severity = "Warning";
        SourceSheetName = string.Empty;
        FieldName = string.Empty;
        Description = string.Empty;
    }

    public Guid? MigrationRunId { get; private set; }
    public string RuleCode { get; private set; }
    public string Severity { get; private set; }
    public string SourceSheetName { get; private set; }
    public int SourceRowNumber { get; private set; }
    public string? SourceBusinessKey { get; private set; }
    public string FieldName { get; private set; }
    public string Description { get; private set; }
    public bool IsBlocking { get; private set; }
    public QualityDisposition Disposition { get; private set; }
    public string? ResolutionNotes { get; private set; }
    public string? ResolvedByActorId { get; private set; }
    public DateTimeOffset? ResolvedAtUtc { get; private set; }

    public static DataQualityException Create(
        Guid? migrationRunId,
        string ruleCode,
        string severity,
        string sourceSheetName,
        int sourceRowNumber,
        string? sourceBusinessKey,
        string fieldName,
        string description,
        bool isBlocking)
    {
        if (string.IsNullOrWhiteSpace(ruleCode))
            throw new DomainException("QUALITY_RULE_CODE_REQUIRED", "Quality rule code is required.");
        if (string.IsNullOrWhiteSpace(sourceSheetName))
            throw new DomainException("SOURCE_SHEET_REQUIRED", "Source sheet name is required.");

        return new DataQualityException(
            Guid.CreateVersion7(),
            migrationRunId,
            ruleCode.Trim().ToUpperInvariant(),
            string.IsNullOrWhiteSpace(severity) ? (isBlocking ? "Blocking" : "Warning") : severity.Trim(),
            sourceSheetName.Trim(),
            sourceRowNumber,
            string.IsNullOrWhiteSpace(sourceBusinessKey) ? null : sourceBusinessKey.Trim(),
            string.IsNullOrWhiteSpace(fieldName) ? "*" : fieldName.Trim(),
            description.Trim(),
            isBlocking,
            isBlocking ? QualityDisposition.Blocking : QualityDisposition.Open);
    }

    public void Triage(QualityDisposition newDisposition, string resolutionNotes, string actorId, DateTimeOffset utcNow)
    {
        if (string.IsNullOrWhiteSpace(resolutionNotes))
        {
            throw new DomainException("QUALITY_RESOLUTION_NOTES_REQUIRED", "Resolution notes are required to triage a data quality exception.");
        }

        Disposition = newDisposition;
        IsBlocking = newDisposition == QualityDisposition.Blocking;
        ResolutionNotes = resolutionNotes.Trim();
        ResolvedByActorId = actorId.Trim();
        ResolvedAtUtc = utcNow;
    }
}
