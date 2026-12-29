import { ReadinessGuide } from '@/features/migration/readiness-guide';
import Link from 'next/link';
import { PageHeading, WorkspaceDataError, WorkspacePanel } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ContractRegistryStatus } from '@/features/migration/contracts/components/contract-registry-status';
import { LiveSheetImportWizard, LiveWorkbookDiagnostics } from '@/features/migration/migration-tools';
import { LiveReadinessPanel } from '@/features/migration/readiness/live-readiness-panel';
import { MigrationTabs } from '@/features/migration/readiness/migration-tabs';
import { deriveReleaseReadiness } from '@/features/migration/readiness/release-readiness';
import { ReconciliationScorecard } from '@/features/migration/rehearsals/components/reconciliation-scorecard';
import type { ApiSchema } from '@/types/openapi.generated';

async function LiveMigration() {
  const [contracts, runs, blockingExceptions] = await Promise.all([
    serverApiFetch<ReadonlyArray<ApiSchema<'ContractRegistryStatusDto'>>>('/api/v1/migration/contracts'),
    serverApiFetch<ReadonlyArray<ApiSchema<'MigrationReconciliationScorecardDto'>>>('/api/v1/migration/rehearsals'),
    serverApiFetch<ApiSchema<'CursorPageOfDataQualityExceptionDto'>>(
      '/api/v1/migration/quality-exceptions?blockingOnly=true&disposition=Blocking&limit=100')
  ]);
  const readiness = deriveReleaseReadiness({
    contracts: contracts.data, runs: runs.data, blockingExceptions: blockingExceptions.data
  });

  return (
    <div className="eq-screen">
      <LiveReadinessPanel readiness={readiness} />
      <h2>Migration tools</h2>
      <div id="contract-checks">
        <WorkspacePanel title="Source inventory and contract checks">
          <WorkspaceDataError error={contracts.error} />
          {contracts.data ? <ContractRegistryStatus contracts={contracts.data} /> : null}
          <LiveWorkbookDiagnostics />
        </WorkspacePanel>
      </div>
      <LiveSheetImportWizard />
      <WorkspacePanel title="Rehearsal and reconciliation">
        <WorkspaceDataError error={runs.error} />
        {runs.data ? <ReconciliationScorecard runs={runs.data} /> : null}
      </WorkspacePanel>
    </div>
  );
}

export default async function MigrationControlPlanePage({ searchParams }: {
  readonly searchParams: Promise<{ view?: string | string[] }>;
}) {
  const view = (await searchParams).view === 'plan' ? 'plan' : 'live';

  return (
    <div>
      <PageHeading tag="Administration" title="Data migration"
        description="See what still blocks live cutover, run the checks, and review each release gate.">
        <Link href="/migration/quality-exceptions" className="eq-btn no-underline">
          Data Quality Exception Queue
        </Link>
      </PageHeading>
      <MigrationTabs current={view} />
      {view === 'plan' ? <ReadinessGuide /> : <LiveMigration />}
    </div>
  );
}
