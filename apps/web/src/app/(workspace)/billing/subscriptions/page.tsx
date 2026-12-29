import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { SubscriptionDueMonitor } from '@/features/billing/subscriptions/components/subscription-due-monitor';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function SubscriptionsPage() {
  const { data, error } = await serverApiFetch<ReadonlyArray<ApiSchema<'SubscriptionDueSummaryDto'>>>(
    '/api/v1/billing/subscriptions/due-summary'
  );

  return (
    <div>
      <PageHeading tag="Finance / Subscription monitoring" title="Subscriptions"
        description="Track planned charges, payment history and due dates." />
      <WorkspaceDataError error={error} />
      {data ? <SubscriptionDueMonitor initialSubscriptions={data} /> : null}
    </div>
  );
}
