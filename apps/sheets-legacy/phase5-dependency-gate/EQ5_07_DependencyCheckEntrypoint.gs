function EQ5_runDependencyGate(spreadsheetId) {
  const ctx = EQ5_buildCheckContext(spreadsheetId);
  EQ5_runWorkbookAndSheetChecks(ctx);
  EQ5_runHeaderAndStructureChecks(ctx);
  EQ5_runSemanticAndAdapterChecks(ctx);

  let dataset = null;
  if (ctx.findings.every((f) => f.severity !== 'BLOCK')) {
    dataset = EQ4_assembleCanonicalDataset(spreadsheetId);
    EQ5_runIdentifierAndReferenceChecks(ctx, dataset);
  }

  return EQ5_decideSafetyVerdict(ctx.findings);
}
