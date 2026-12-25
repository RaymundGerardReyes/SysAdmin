import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ReconciliationScorecard } from '@/features/migration/rehearsals/components/reconciliation-scorecard';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function MigrationRehearsalDetailPage({
  params
}: {
  readonly params: Promise<{ runId: string }>;
}) {
  const { runId } = await params;
  const { data } = await serverApiFetch<ReadonlyArray<ApiSchema<'MigrationReconciliationScorecardDto'>>>(
    '/api/v1/migration/rehearsals'
  );
  const matching = (data ?? []).filter((r) => r.runId === runId);

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href="/migration">Back to Migration Control Plane</Link>
      </p>
      <h1 id="main-heading" tabIndex={-1}>
        Migration Rehearsal Run ({runId})
      </h1>
      <ReconciliationScorecard runs={matching} />
    </div>
  );
}
