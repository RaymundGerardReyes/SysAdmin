import { resolveServerSession } from '@/lib/auth/session.server';
import { hasPermission } from '@/lib/auth/permission-guard';
import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ServiceLoginsSummary } from '@/features/access/accounts/components/service-logins-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { SubscriptionDetailPanel } from '@/features/billing/subscriptions/components/subscription-detail-panel';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function SubscriptionDetailPage({
  params
}: {
  readonly params: Promise<{ subscriptionId: string }>;
}) {
  const { subscriptionId } = await params;
  const session = await resolveServerSession();
  const canInspect = hasPermission(session, 'Governance.SearchAuditEvents');
  const { data, error } = await serverApiFetch<ApiSchema<'SubscriptionDueSummaryDto'>>(
    `/api/v1/billing/subscriptions/${encodeURIComponent(subscriptionId)}`
  );
  const logins = data && hasPermission(session, 'Access.ListServiceAccounts')
    ? await serverApiFetch<ReadonlyArray<ApiSchema<'ServiceAccountDto'>>>(
        `/api/v1/access/service-accounts?serviceId=${encodeURIComponent(data.serviceId)}`
      )
    : null;

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href="/billing/subscriptions">Back to Subscriptions</Link>
        {data && canInspect && <Link className="ml-5"
          href={'/governance/audit?entityType=Subscription&entityId=' + encodeURIComponent(data.id)}>View history →</Link>}
      </p>
      {error || !data ? (
        <>
          <h1 id="main-heading" tabIndex={-1}>
            Subscription unavailable
          </h1>
          <AlertBanner tone="warning" title={error?.summary ?? 'Subscription unavailable'}>
            {error?.actionableGuidance ?? 'Return to subscriptions and choose an available plan.'}
          </AlertBanner>
        </>
      ) : (
        <SubscriptionDetailPanel initialSubscription={data} />
      )}
      {data && !error && <Link
        href={`/billing/subscriptions/${encodeURIComponent(subscriptionId)}/payments`}
        className="eq-btn eq-btn-primary"
        style={{ textDecoration: 'none' }}
      >
        Review payments and record a payment
      </Link>}
      {data && logins?.data && <div className="mt-5">
        <ServiceLoginsSummary serviceId={data.serviceId} serviceName={data.serviceName} accounts={logins.data} />
      </div>}
      {logins?.error && <AlertBanner tone="warning" title="Logins could not be loaded">{logins.error.summary}</AlertBanner>}
    </div>
  );
}
