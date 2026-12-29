import Link from 'next/link';
import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { PaymentLedgerTable } from '@/features/billing/payments/components/payment-ledger-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function SubscriptionPaymentsPage({
  params
}: {
  readonly params: Promise<{ subscriptionId: string }>;
}) {
  const { subscriptionId } = await params;
  const id = encodeURIComponent(subscriptionId);
  const [plan, ledger] = await Promise.all([
    serverApiFetch<ApiSchema<'SubscriptionDueSummaryDto'>>('/api/v1/billing/subscriptions/' + id),
    serverApiFetch<ApiSchema<'CursorPageOfPaymentLedgerItemDto'>>('/api/v1/billing/payments?subscriptionId=' + id)
  ]);
  const subscription = plan.data;

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href={`/billing/subscriptions/${encodeURIComponent(subscriptionId)}`}>
          Back to Subscription
        </Link>
      </p>
      <PageHeading tag="Subscriptions / Payment history" title={subscription?.serviceName ?? 'Payment ledger'}
        description={subscription ? subscription.businessId + ' · ' + subscription.planName + ' · ' + subscription.currencyCode
          : 'Return to subscriptions and select an available plan.'} />
      <WorkspaceDataError error={plan.error ?? ledger.error} />
      {subscription && ledger.data && <div className="eq-panel">
        <PaymentLedgerTable key={subscription.id} subscriptionId={subscription.id} subscription={subscription}
          initialEntries={ledger.data.items} nextCursor={ledger.data.nextCursor} hasMore={ledger.data.hasMore} />
      </div>}
      <Link href="/billing/subscriptions">Back to subscriptions</Link>
    </div>
  );
}
