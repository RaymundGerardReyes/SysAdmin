import Link from 'next/link';
import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import type { MigrationReconciliationScorecardDto } from '../../api/migration.client';

export interface ReconciliationScorecardProps {
  readonly runs: ReadonlyArray<MigrationReconciliationScorecardDto>;
}

export function ReconciliationScorecard({ runs }: ReconciliationScorecardProps) {
  return (
    <DataTable
      caption="Migration Rehearsal Count-Equation Reconciliation Scorecards"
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
        { key: 'mode', header: 'Mode', render: (r) => (r.isDryRun ? 'Dry-Run' : 'Staging Apply') },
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
            <Badge tone={r.isCountEquationBalanced ? 'success' : 'danger'}>
              {r.isCountEquationBalanced ? 'Balanced' : 'Mismatch'}
            </Badge>
          )
        },
        {
          key: 'status',
          header: 'Verdict',
          render: (r) => (
            <Badge tone={r.status === 'Passed' ? 'success' : 'danger'}>{r.status}</Badge>
          )
        }
      ]}
    />
  );
}
