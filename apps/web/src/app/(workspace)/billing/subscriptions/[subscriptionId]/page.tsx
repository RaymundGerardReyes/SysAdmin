import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { BillingDueBadge } from '@/components/status/billing-due-badge';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function SubscriptionDetailPage({
  params
}: {
  readonly params: Promise<{ subscriptionId: string }>;
}) {
  const { subscriptionId } = await params;
  const { data } = await serverApiFetch<ReadonlyArray<ApiSchema<'SubscriptionDueSummaryDto'>>>(
    '/api/v1/billing/subscriptions/due-summary'
  );
  const sub = (data ?? []).find((s) => s.id === subscriptionId) ?? null;

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href="/billing/subscriptions">Back to Subscriptions</Link>
      </p>
      <h1 id="main-heading" tabIndex={-1}>
        {sub ? `${sub.serviceName} — ${sub.planName}` : `Subscription ${subscriptionId}`}
      </h1>
      {sub ? (
        <div style={{ marginBlockEnd: '1.25rem' }}>
          <BillingDueBadge
            calculatedDueStatus={sub.calculatedDueStatus}
            verificationStatus={sub.verificationStatus}
            verifiedNextDueDate={sub.verifiedNextDueDate}
          />
        </div>
      ) : null}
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
