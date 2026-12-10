import { WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { SubscriptionDueMonitor } from '@/features/billing/subscriptions/components/subscription-due-monitor';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function SubscriptionsPage() {
  const { data, error } = await serverApiFetch<ReadonlyArray<ApiSchema<'SubscriptionDueSummaryDto'>>>(
    '/api/v1/billing/subscriptions/due-summary'
  );

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Subscriptions
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1.25rem' }}>
        Unverified next due dates remain distinct from Current standing until verified against vendor invoices.
      </p>
      <WorkspaceDataError error={error} />
      {data ? <SubscriptionDueMonitor initialSubscriptions={data} /> : null}
    </div>
  );
}
