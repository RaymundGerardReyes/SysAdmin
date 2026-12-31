import Link from 'next/link';
import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import { WorkspaceDataError, WorkspacePanel } from '@/components/ui/workspace-panel';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { formatCurrency } from '@/lib/utils/currency';
import type { ApiSchema } from '@/types/openapi.generated';
import { dueLabel, paymentAction, requestState, type PaymentDueItem } from '../payment-due';

export function NeedsPaymentPanel({ data, error }: {
  readonly data: ApiSchema<'PaymentsDueDto'> | null;
  readonly error: TranslatedUiError | null;
}) {
  return (
    <WorkspacePanel title="Needs payment" subtitle="Bills that reached their reminder date, most urgent first."
      action={data && data.totals.length > 0 && <p className="font-semibold">
        Total to pay: {data.totals.map((total) => formatCurrency(Number(total.amount), total.currencyCode)).join(' + ')}
      </p>}>
      <WorkspaceDataError error={error} />
      {data && <DataTable
        caption="Bills that need payment"
        rows={data.items}
        getRowKey={(row) => row.subscriptionId}
        emptyMessage="Nothing needs payment right now."
        columns={[
          { key: 'bill', header: 'Bill', isRowHeader: true, render: (row) => <span className="wrap-anywhere">{row.serviceName}
            <small className="block text-xs font-normal text-text-muted">{row.planName} · {row.businessId}</small></span> },
          { key: 'amount', header: 'Amount', render: (row) => formatCurrency(Number(row.amount), row.currencyCode) },
          { key: 'due', header: 'Due date', render: (row) => <>{row.dueDate}<DueState item={row} /></> },
          { key: 'request', header: 'Purchase request', render: (row) => <RequestState item={row} /> },
          { key: 'action', header: 'Next action', render: (row) => {
            const action = paymentAction(row);
            return <Link className="font-semibold text-brand-accent" href={action.href}
              aria-label={`${action.label} for ${row.serviceName}`}>{action.label} →</Link>;
          } }
        ]}
      />}
    </WorkspacePanel>
  );
}

function DueState({ item }: { readonly item: PaymentDueItem }) {
  const daysUntilDue = Number(item.daysUntilDue);
  if (item.isPaid) return <span className="block"><Badge tone="success">Paid. Set the next due date</Badge></span>;
  return <span className="block"><Badge tone={daysUntilDue < 0 ? 'danger' : daysUntilDue === 0 ? 'warning' : 'info'}>
    {dueLabel(daysUntilDue)}</Badge></span>;
}

function RequestState({ item }: { readonly item: PaymentDueItem }) {
  if (!item.requestStatus) return <span className="text-text-muted">None</span>;
  const state = requestState(item.requestStatus);
  return <><Badge tone={state.tone}>{state.label}</Badge>
    {item.requestReason && <small className="block text-text-muted wrap-anywhere">{item.requestReason}</small>}</>;
}
