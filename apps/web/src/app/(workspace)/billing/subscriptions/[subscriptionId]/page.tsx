import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { AlertBanner } from '@/components/ui/alert-banner';
import { SubscriptionDetailPanel } from '@/features/billing/subscriptions/components/subscription-detail-panel';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function SubscriptionDetailPage({
  params
}: {
  readonly params: Promise<{ subscriptionId: string }>;
}) {
  const { subscriptionId } = await params;
  const { data, error } = await serverApiFetch<ApiSchema<'SubscriptionDueSummaryDto'>>(
    `/api/v1/billing/subscriptions/${encodeURIComponent(subscriptionId)}`
  );

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href="/billing/subscriptions">Back to Subscriptions</Link>
      </p>
      {error || !data ? (
        <>
          <h1 id="main-heading" tabIndex={-1}>
            Subscription {subscriptionId}
          </h1>
          <AlertBanner tone="warning" title={error?.summary ?? 'Subscription unavailable'}>
            {error?.actionableGuidance ?? 'Verify the subscription UUID and backend connectivity.'}
          </AlertBanner>
        </>
      ) : (
        <SubscriptionDetailPanel initialSubscription={data} />
      )}
      <Link
        href={`/billing/subscriptions/${encodeURIComponent(subscriptionId)}/payments`}
        className="eq-btn eq-btn-primary"
        style={{ textDecoration: 'none' }}
      >
        Open Append-Only Payment Ledger
      </Link>
    </div>
  );
}
