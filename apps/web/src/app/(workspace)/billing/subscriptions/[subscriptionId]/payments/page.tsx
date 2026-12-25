import Link from 'next/link';
import { WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { PaymentLedgerTable } from '@/features/billing/payments/components/payment-ledger-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function SubscriptionPaymentsPage({
  params
}: {
  readonly params: Promise<{ subscriptionId: string }>;
}) {
  const { subscriptionId } = await params;
  const { data, error } = await serverApiFetch<ApiSchema<'CursorPageOfPaymentLedgerItemDto'>>(
    `/api/v1/billing/payments?subscriptionId=${encodeURIComponent(subscriptionId)}`
  );

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href={`/billing/subscriptions/${encodeURIComponent(subscriptionId)}`}>
          Back to Subscription
        </Link>
      </p>
      <h1 id="main-heading" tabIndex={-1}>
        Append-Only Payment Ledger
      </h1>
      <WorkspaceDataError error={error} />
      {data ? <div className="eq-panel"><PaymentLedgerTable subscriptionId={subscriptionId} initialEntries={data.items} /></div> : null}
    </div>
  );
}
