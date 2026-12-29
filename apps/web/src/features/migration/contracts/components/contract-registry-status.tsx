import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import { formatIsoDate } from '@/lib/utils/dates';
import type { ContractRegistryStatusDto } from '../../api/migration.client';
import { contractStatus, expectedTab, isWrongTab } from '../contract-catalog';

export interface ContractRegistryStatusProps {
  readonly contracts: ReadonlyArray<ContractRegistryStatusDto>;
}

export function ContractRegistryStatus({ contracts }: ContractRegistryStatusProps) {
  return (
    <DataTable
      caption="Google Sheets Schema Contract Registry (ThirdPartyLegacyV1 Permanently Blocked)"
      emptyMessage="No contract has been checked yet. Snapshot a sheet tab below to add the first one."
      rows={contracts}
      getRowKey={(c) => c.contractKey}
      columns={[
        { key: 'key', header: 'Contract Key', isRowHeader: true, render: (c) => <code>{c.contractKey}</code> },
        { key: 'tab', header: 'Sheet Tab', render: (c) => (
          <>
            {c.sheetTabName}
            {isWrongTab(c) && <span className="block text-xs text-status-warning">Expected {expectedTab(c.contractKey)}</span>}
          </>
        ) },
        { key: 'version', header: 'Version', render: (c) => c.contractVersion },
        {
          key: 'status',
          header: 'Gate Verdict',
          render: (c) => {
            const { label, tone } = contractStatus(c.status);
            return <Badge tone={tone}>{label}</Badge>;
          }
        },
        { key: 'evaluated', header: 'Evaluated', render: (c) => formatIsoDate(c.evaluatedAtUtc) }
      ]}
    />
  );
}
