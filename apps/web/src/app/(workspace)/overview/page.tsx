import Image from 'next/image';
import Link from 'next/link';
import downloadIcon from '@/assets/workspace/Download.svg';
import employeeIcon from '@/assets/workspace/Users1.svg';
import serviceIcon from '@/assets/workspace/AppWindow1.svg';
import subscriptionIcon from '@/assets/workspace/Layers.svg';
import calendarIcon from '@/assets/workspace/CalendarCheck.svg';
import { BillingDueBadge } from '@/components/status/billing-due-badge';
import { SyncHealthIndicator } from '@/components/status/sync-health-indicator';
import { DataTable } from '@/components/tables/data-table';
import { WorkspaceDataError, WorkspacePanel } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { hasPermission } from '@/lib/auth/permission-guard';
import { resolveServerSession } from '@/lib/auth/session.server';
import { formatCurrency } from '@/lib/utils/currency';
import { formatIsoDate } from '@/lib/utils/dates';
import type { ApiSchema } from '@/types/openapi.generated';

type Subscription = ApiSchema<'SubscriptionDueSummaryDto'>;

const subscriptionHref = (id: string) => '/billing/subscriptions/' + encodeURIComponent(id);

export default async function OverviewPage() {
  const session = await resolveServerSession();
  const canSeeBilling = hasPermission(session, 'Billing.GetSubscriptionDueSummary');
  const canSeeInbox = hasPermission(session, 'Notifications.ListUserNotifications');
  const canSeeAudit = hasPermission(session, 'Governance.SearchAuditEvents');
  const [overview, billing, inbox, audit] = await Promise.all([
    serverApiFetch<ApiSchema<'OverviewDashboardDto'>>('/api/v1/reporting/overview'),
    canSeeBilling
      ? serverApiFetch<ReadonlyArray<Subscription>>('/api/v1/billing/subscriptions/due-summary')
      : null,
    canSeeInbox
      ? serverApiFetch<ApiSchema<'NotificationInboxPageDto'>>('/api/v1/notifications?unreadOnly=true&limit=3')
      : null,
    canSeeAudit
      ? serverApiFetch<ApiSchema<'CursorPageOfAuditEventSummaryDto'>>('/api/v1/governance/audit/events?limit=3')
      : null
  ]);
  const data = overview.data;
  const active = billing?.data?.filter((item) => item.subscriptionStatus === 'Active');
  const renewals = active
    ?.filter((item) => item.verificationStatus === 'Verified' && item.verifiedNextDueDate &&
      item.calculatedDueStatus !== 'Overdue')
    .sort((a, b) => (a.verifiedNextDueDate ?? '').localeCompare(b.verifiedNextDueDate ?? ''))
    .slice(0, 3);
  const metrics = [
    { label: 'Active employees', value: data?.activeEmployeeCount, icon: employeeIcon, size: 18,
      href: hasPermission(session, 'Core.ListEmployees') ? '/core/employees' : null },
    { label: 'External services', value: data?.activeServiceCount, icon: serviceIcon, size: 18,
      href: hasPermission(session, 'Access.ListServices') ? '/access/services' : null },
    { label: 'Active subscriptions', value: active?.length, icon: subscriptionIcon, size: 18,
      href: '/billing/subscriptions' },
    { label: 'Upcoming renewals', value: data?.upcomingDueSubscriptionCount, icon: calendarIcon, size: 17,
      href: '/billing/subscriptions' }
  ];

  return (
    <div className="eq-overview">
      <header className="eq-overview-enter flex flex-wrap items-center justify-between gap-4">
        <div>
          <p className="mb-2 text-xs font-bold text-brand-accent uppercase">Workspace / Overview</p>
          <h1 id="main-heading" tabIndex={-1}>Your operations, in focus</h1>
          <p className="mt-2 text-sm text-text-muted">People, access, billing, and upcoming renewals.</p>
        </div>
        {hasPermission(session, 'Reporting.ExecuteAuthorizedRankedSearch') ? (
          <Link href="/reporting" className="eq-btn no-underline">
            <Image src={downloadIcon} width={16} height={16} unoptimized alt="" /> Reporting &amp; export
          </Link>
        ) : null}
      </header>
      <WorkspaceDataError error={overview.error} />
      <section aria-label="Operational metrics" className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        {metrics.filter((item) => canSeeBilling || item.href !== '/billing/subscriptions').map((item, index) => (
          <div key={item.label} className="eq-panel eq-overview-enter" style={{ animationDelay: (160 + index * 80) + 'ms' }}>
            <div className="flex items-center justify-between gap-3 text-sm text-text-muted">
              {item.label}
              <Image src={item.icon} width={item.size} height={item.size} unoptimized alt="" />
            </div>
            <p className="mt-3 text-3xl font-bold tabular-nums">
              {item.href ? <Link href={item.href}>{String(item.value ?? '—')}</Link> : String(item.value ?? '—')}
            </p>
          </div>
        ))}
      </section>
      <div className="eq-overview-enter grid items-start gap-4 xl:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]">
        {canSeeBilling ? (
          <WorkspacePanel title="Needs attention">
            <WorkspaceDataError error={billing?.error ?? null} />
            {data ? (
              <DataTable
                caption="Urgent and unverified subscriptions"
                rows={data.urgentSubscriptions}
                getRowKey={(row) => row.id}
                emptyMessage="No urgent or unverified subscriptions."
                columns={[
                  { key: 'record', header: 'Record', isRowHeader: true,
                    render: (row) => <>{row.serviceName} · {row.businessId}</> },
                  { key: 'status', header: 'Status', render: (row) => <DueBadge subscription={row} /> },
                  { key: 'action', header: 'Next action',
                    render: (row) => <Link className="font-semibold text-brand-accent" href={subscriptionHref(row.id)}>Open subscription →</Link> }
                ]}
              />
            ) : null}
          </WorkspacePanel>
        ) : null}
        {canSeeInbox ? (
          <WorkspacePanel title="Today's worklist">
            <WorkspaceDataError error={inbox?.error ?? null} />
            {inbox?.data?.page.items.length ? (
              <ul className="grid gap-3">
                {inbox.data.page.items.map((item) => (
                  <li key={item.id} className="rounded-md bg-surface-muted p-3 text-sm">
                    <strong>{item.title}</strong>
                    <p className="mb-1 text-text-muted">{item.message}</p>
                    <Link className="font-semibold text-brand-accent" href="/notifications">Open inbox →</Link>
                  </li>
                ))}
              </ul>
            ) : inbox?.data ? <p className="text-sm text-text-muted">No unread notifications.</p> : null}
          </WorkspacePanel>
        ) : null}
      </div>
      <div className="eq-overview-enter grid items-start gap-4 xl:grid-cols-[minmax(0,2fr)_minmax(0,1fr)]">
        {canSeeBilling ? (
          <WorkspacePanel title="Renewal timeline">
            <WorkspaceDataError error={billing?.error ?? null} />
            {renewals?.length ? (
              <ul className="grid gap-3 sm:grid-cols-3">
                {renewals.map((item) => (
                  <li key={item.id} className="rounded-lg border-t-2 border-brand-accent bg-surface-muted p-3 text-sm">
                    <p className="mb-2 text-lg font-bold">{formatIsoDate(item.verifiedNextDueDate)}</p>
                    <Link href={subscriptionHref(item.id)} className="font-semibold">{item.serviceName}</Link>
                    <p className="my-1 text-text-muted">{formatCurrency(Number(item.expectedAmount), item.currencyCode)}</p>
                    <DueBadge subscription={item} />
                  </li>
                ))}
              </ul>
            ) : billing?.data ? <p className="text-sm text-text-muted">No upcoming verified renewals.</p> : null}
          </WorkspacePanel>
        ) : null}
        {canSeeAudit ? (
          <WorkspacePanel title="Recent changes">
            <WorkspaceDataError error={audit?.error ?? null} />
            {audit?.data?.items.length ? (
              <ul className="grid gap-2 text-sm">
                {audit.data.items.map((item) => (
                  <li key={item.id}>
                    <Link className="font-semibold text-brand-accent" href={'/governance/audit?eventId=' + encodeURIComponent(item.id)}>
                      {item.actionType}
                    </Link>
                    <p className="text-text-muted">{formatIsoDate(item.occurredAtUtc)} · {item.resultStatus}</p>
                  </li>
                ))}
              </ul>
            ) : audit?.data ? <p className="text-sm text-text-muted">No recent changes.</p> : null}
          </WorkspacePanel>
        ) : null}
      </div>
      {data ? <SyncHealthIndicator status={data.loginRegistrySyncStatus} lastObservedAtUtc={data.lastLoginRegistrySyncAtUtc} /> : null}
    </div>
  );
}

function DueBadge({ subscription }: { readonly subscription: Subscription }) {
  return <BillingDueBadge calculatedDueStatus={subscription.calculatedDueStatus}
    verificationStatus={subscription.verificationStatus} />;
}
