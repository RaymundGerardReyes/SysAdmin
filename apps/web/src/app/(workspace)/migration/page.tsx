import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ContractRegistryStatus } from '@/features/migration/contracts/components/contract-registry-status';
import { WorkbookDiagnosticsPanel } from '@/features/migration/contracts/components/workbook-diagnostics-panel';
import { ControlledSheetImportWizard } from '@/features/migration/rehearsals/components/controlled-sheet-import-wizard';
import { ReconciliationScorecard } from '@/features/migration/rehearsals/components/reconciliation-scorecard';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function MigrationControlPlanePage() {
  const [{ data: contracts }, { data: runs }] = await Promise.all([
    serverApiFetch<ReadonlyArray<ApiSchema<'ContractRegistryStatusDto'>>>('/api/v1/migration/contracts'),
    serverApiFetch<ReadonlyArray<ApiSchema<'MigrationReconciliationScorecardDto'>>>('/api/v1/migration/rehearsals')
  ]);

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBlockEnd: '1.25rem', flexWrap: 'wrap', gap: '1rem' }}>
        <div>
          <h1 id="main-heading" tabIndex={-1} style={{ margin: 0 }}>
            Migration Control Plane
          </h1>
          <p style={{ margin: '0.25rem 0 0', color: 'var(--text-muted)' }}>
            Schema contract safety gates, blocking quality exceptions, and count-equation staging rehearsals.
          </p>
        </div>
        <Link href="/migration/quality-exceptions" className="eq-btn" style={{ textDecoration: 'none' }}>
          Data Quality Exception Queue
        </Link>
      </div>

      <ControlledSheetImportWizard />
      <WorkbookDiagnosticsPanel />

      <section aria-labelledby="contracts-heading" style={{ marginBlockEnd: '1.5rem' }}>
        <h2 id="contracts-heading">Schema Contract Registry</h2>
        <ContractRegistryStatus contracts={contracts ?? []} />
      </section>

      <section aria-labelledby="rehearsals-heading">
        <h2 id="rehearsals-heading">Recent Rehearsal Runs</h2>
        <ReconciliationScorecard runs={runs ?? []} />
      </section>
    </div>
  );
}
