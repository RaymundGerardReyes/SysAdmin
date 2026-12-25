import { DataTable } from '@/components/tables/data-table';
import { Badge, type BadgeTone } from '@/components/ui/badge';
import { formatIsoDate } from '@/lib/utils/dates';
import type { ContractRegistryStatusDto } from '../../api/migration.client';

export interface ContractRegistryStatusProps {
  readonly contracts: ReadonlyArray<ContractRegistryStatusDto>;
}

export function ContractRegistryStatus({ contracts }: ContractRegistryStatusProps) {
  return (
    <DataTable
      caption="Google Sheets Schema Contract Registry (ThirdPartyLegacyV1 Permanently Blocked)"
      rows={contracts}
      getRowKey={(c) => c.contractKey}
      columns={[
        { key: 'key', header: 'Contract Key', isRowHeader: true, render: (c) => <code>{c.contractKey}</code> },
        { key: 'tab', header: 'Sheet Tab', render: (c) => c.sheetTabName },
        { key: 'version', header: 'Version', render: (c) => c.contractVersion },
        {
          key: 'status',
          header: 'Gate Verdict',
          render: (c) => {
            const tone: BadgeTone =
              c.status === 'Allowed'
                ? 'success'
                : c.status === 'BlockedLegacyFormat' || c.status === 'DriftDetected'
                  ? 'danger'
                  : 'warning';
            return <Badge tone={tone}>{c.status}</Badge>;
          }
        },
        { key: 'evaluated', header: 'Evaluated', render: (c) => formatIsoDate(c.evaluatedAtUtc) }
      ]}
    />
  );
}
