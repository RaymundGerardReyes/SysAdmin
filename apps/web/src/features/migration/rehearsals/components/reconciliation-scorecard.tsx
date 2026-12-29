import Link from 'next/link';
import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import { formatUtcTimestamp } from '@/lib/utils/dates';
import type { MigrationReconciliationScorecardDto } from '../../api/migration.client';
import { runDifference, runVerdict } from '../cutover-policy';

export interface ReconciliationScorecardProps {
  readonly runs: ReadonlyArray<MigrationReconciliationScorecardDto>;
}

export function ReconciliationScorecard({ runs }: ReconciliationScorecardProps) {
  return (
    <DataTable
      caption="Migration Rehearsal Count-Equation Reconciliation Scorecards"
      emptyMessage="No rehearsal is recorded yet. Complete step 2 above to add the first run."
      rows={runs}
      getRowKey={(r) => r.runId}
      columns={[
        {
          key: 'run',
          header: 'Run ID',
          isRowHeader: true,
          render: (r) => (
            <Link href={`/migration/rehearsals/${encodeURIComponent(r.runId)}`}>
              <code>{r.runId}</code>
            </Link>
          )
        },
        { key: 'completed', header: 'Completed', render: (r) => formatUtcTimestamp(r.completedAtUtc) },
        { key: 'mode', header: 'Mode', render: (r) => (r.isDryRun ? 'Dry run' : 'Non-dry run') },
        {
          key: 'counts',
          header: 'Source = Staged + Quarantined + Empty',
          render: (r) =>
            `${String(r.sourceRowCount)} = ${String(r.stagedValidCount)} + ${String(r.quarantinedExceptionCount)} + ${String(r.skippedEmptyCount)}`
        },
        {
          key: 'balanced',
          header: 'Equation',
          render: (r) => (
            <Badge tone={r.isCountEquationBalanced ? 'success' : 'danger'} className="whitespace-nowrap">
              {r.isCountEquationBalanced ? 'Balanced' : `Off by ${Math.abs(runDifference(r))}`}
            </Badge>
          )
        },
        {
          key: 'status',
          header: 'Verdict',
          render: (r) => {
            const verdict = runVerdict(r);
            return <Badge tone={verdict.tone} className="whitespace-nowrap">{verdict.label}</Badge>;
          }
        }
      ]}
    />
  );
}
