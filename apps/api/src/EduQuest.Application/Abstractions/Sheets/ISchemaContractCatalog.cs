using EduQuest.Domain.Migration.Contracts;

namespace EduQuest.Application.Abstractions.Sheets;

/// <summary>The registered source of truth for one sheet contract: which tab it reads and which columns it expects.</summary>
public sealed record SchemaContractReference(
    string ContractKey,
    string SheetTabName,
    string Version,
    IReadOnlyList<string> ExpectedHeaders,
    SchemaFingerprint ExpectedFingerprint,
    bool IsBlockedLegacy)
{
    /// <summary>False when a stored check used another tab or baseline, so its verdict proves nothing about this contract.</summary>
    public bool Matches(string sheetTabName, string expectedFingerprint) =>
        IsOwnTab(sheetTabName)
        && string.Equals(ExpectedFingerprint.Value, expectedFingerprint, StringComparison.OrdinalIgnoreCase);

    public bool IsOwnTab(string sheetTabName) =>
        string.Equals(SheetTabName, sheetTabName.Trim(), StringComparison.OrdinalIgnoreCase);
}

public interface ISchemaContractCatalog
{
    SchemaContractReference? Find(string contractKey);

    SchemaFingerprint ComputeFingerprint(IEnumerable<string> headers);
}
