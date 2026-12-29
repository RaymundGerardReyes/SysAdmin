import Link from 'next/link';
import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ReconciliationScorecard } from '@/features/migration/rehearsals/components/reconciliation-scorecard';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function MigrationRehearsalDetailPage({
  params
}: {
  readonly params: Promise<{ runId: string }>;
}) {
  const { runId } = await params;
  const { data, error } = await serverApiFetch<ReadonlyArray<ApiSchema<'MigrationReconciliationScorecardDto'>>>(
    `/api/v1/migration/rehearsals?runId=${encodeURIComponent(runId)}`
  );

  return (
    <div>
      <PageHeading tag="Migration & release" title="Migration Rehearsal Run" description={runId}>
        <Link href="/migration" className="eq-btn no-underline">Back to Migration</Link>
      </PageHeading>
      <WorkspaceDataError error={error} />
      {data ? <ReconciliationScorecard runs={data} /> : null}
      {data?.[0]?.summaryNotes ? <p>{data[0].summaryNotes}</p> : null}
    </div>
  );
}
