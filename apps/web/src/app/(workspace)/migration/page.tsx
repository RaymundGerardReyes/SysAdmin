import Link from 'next/link';
import { Badge } from '@/components/ui/badge';
import { WorkspaceDataError, WorkspacePanel } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ContractRegistryStatus } from '@/features/migration/contracts/components/contract-registry-status';
import { WorkbookDiagnosticsPanel } from '@/features/migration/contracts/components/workbook-diagnostics-panel';
import { ControlledSheetImportWizard } from '@/features/migration/rehearsals/components/controlled-sheet-import-wizard';
import { ReconciliationScorecard } from '@/features/migration/rehearsals/components/reconciliation-scorecard';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function MigrationControlPlanePage() {
  const [contracts, runs] = await Promise.all([
    serverApiFetch<ReadonlyArray<ApiSchema<'ContractRegistryStatusDto'>>>('/api/v1/migration/contracts'),
    serverApiFetch<ReadonlyArray<ApiSchema<'MigrationReconciliationScorecardDto'>>>('/api/v1/migration/rehearsals')
  ]);

  return (
    <div>
      <header className="flex flex-wrap items-center justify-between gap-4">
        <div>
          <h1 id="main-heading" tabIndex={-1}>Migration &amp; release readiness</h1>
          <p className="mt-2 text-sm text-text-muted">Review source contracts, quarantine, and rehearsal results.</p>
        </div>
        <Link href="/migration/quality-exceptions" className="eq-btn no-underline">
          Data Quality Exception Queue
        </Link>
      </header>
      <WorkspacePanel title="Release decision">
        <div><Badge tone="warning">Approval unavailable</Badge></div>
      </WorkspacePanel>
      <WorkspacePanel title="Source inventory and contract checks">
        <WorkspaceDataError error={contracts.error} />
        {contracts.data ? <ContractRegistryStatus contracts={contracts.data} /> : null}
        <WorkbookDiagnosticsPanel />
      </WorkspacePanel>
      <ControlledSheetImportWizard />
      <WorkspacePanel title="Rehearsal and reconciliation">
        <WorkspaceDataError error={runs.error} />
        {runs.data ? <ReconciliationScorecard runs={runs.data} /> : null}
      </WorkspacePanel>
    </div>
  );
}
