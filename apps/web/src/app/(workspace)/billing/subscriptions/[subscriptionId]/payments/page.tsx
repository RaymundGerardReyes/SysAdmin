import Link from 'next/link';
import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { resolveServerSession } from '@/lib/auth/session.server';
import { hasPermission } from '@/lib/auth/permission-guard';
import { PaymentLedgerTable } from '@/features/billing/payments/components/payment-ledger-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function SubscriptionPaymentsPage({
  params
}: {
  readonly params: Promise<{ subscriptionId: string }>;
}) {
  const { subscriptionId } = await params;
  const id = encodeURIComponent(subscriptionId);
  const [session, plan, ledger] = await Promise.all([
    resolveServerSession(),
    serverApiFetch<ApiSchema<'SubscriptionDueSummaryDto'>>('/api/v1/billing/subscriptions/' + id),
    serverApiFetch<ApiSchema<'CursorPageOfPaymentLedgerItemDto'>>('/api/v1/billing/payments?subscriptionId=' + id)
  ]);
  const subscription = plan.data;
  const canSetNextDue = hasPermission(session, 'Billing.UpdateVerifiedNextDue') && hasPermission(session, 'Billing.UpdateSubscription');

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
        <PaymentLedgerTable key={subscription.id} subscriptionId={subscription.id} subscription={subscription} canSetNextDue={canSetNextDue}
          initialEntries={ledger.data.items} nextCursor={ledger.data.nextCursor} hasMore={ledger.data.hasMore} />
      </div>}
      <Link href="/billing/subscriptions">Back to subscriptions</Link>
    </div>
  );
}
