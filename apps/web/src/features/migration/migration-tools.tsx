'use client';

import { useRouter } from 'next/navigation';
import { WorkbookDiagnosticsPanel } from './contracts/components/workbook-diagnostics-panel';
import { ControlledSheetImportWizard } from './rehearsals/components/controlled-sheet-import-wizard';

/** Re-reads the server data after each recorded action so readiness and run history stay current. */
export function LiveWorkbookDiagnostics() {
  const router = useRouter();
  return <WorkbookDiagnosticsPanel onRecorded={() => router.refresh()} />;
}

export function LiveSheetImportWizard() {
  const router = useRouter();
  return <ControlledSheetImportWizard onGateEvaluated={() => router.refresh()} onCompleted={() => router.refresh()} />;
}
