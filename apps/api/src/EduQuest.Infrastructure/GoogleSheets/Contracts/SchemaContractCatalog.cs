using EduQuest.Application.Abstractions.Sheets;
using EduQuest.Domain.Migration.Contracts;

namespace EduQuest.Infrastructure.GoogleSheets.Contracts;

public sealed class SchemaContractCatalog : ISchemaContractCatalog
{
    public SchemaContractReference? Find(string contractKey) =>
        SchemaContractRegistry.Definitions.TryGetValue(contractKey.Trim(), out var def)
            ? new SchemaContractReference(
                def.ContractKey,
                def.DefaultTabName,
                def.Version,
                def.ExpectedHeaders,
                def.ExpectedFingerprint,
                def.IsBlockedLegacy)
            : null;

    public SchemaFingerprint ComputeFingerprint(IEnumerable<string> headers) =>
        SchemaFingerprintCalculator.Compute(headers);
}
