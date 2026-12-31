import Image from 'next/image';
import Link from 'next/link';
import downloadIcon from '@/assets/workspace/Download.svg';
import employeeIcon from '@/assets/workspace/Users1.svg';
import serviceIcon from '@/assets/workspace/AppWindow1.svg';
import subscriptionIcon from '@/assets/workspace/Layers.svg';
import { NeedsPaymentPanel } from '@/features/billing/payments/components/needs-payment-panel';
import { monthlyReserve } from '@/features/billing/subscriptions/monthly-reserve';
import { Badge } from '@/components/ui/badge';
import wallet from '@/assets/workspace/Wallet.svg';
import history from '@/assets/workspace/History1.svg';
import shield from '@/assets/workspace/ShieldCheck1.svg';
import calendarIcon from '@/assets/workspace/CalendarCheck.svg';
import { BillingDueBadge } from '@/components/status/billing-due-badge';
import { SyncHealthIndicator } from '@/components/status/sync-health-indicator';
import { DataTable } from '@/components/tables/data-table';
import { PageHeading, WorkspaceDataError, WorkspacePanel } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { hasPermission } from '@/lib/auth/permission-guard';
import { resolveServerSession } from '@/lib/auth/session.server';
import { formatCurrency } from '@/lib/utils/currency';
import { daysUntilDate, formatIsoDate } from '@/lib/utils/dates';
import type { ApiSchema } from '@/types/openapi.generated';

type Subscription = ApiSchema<'SubscriptionDueSummaryDto'>;

const subscriptionHref = (id: string) => '/billing/subscriptions/' + encodeURIComponent(id);

export default async function OverviewPage() {
  const session = await resolveServerSession();
  const canSeeBilling = hasPermission(session, 'Billing.GetSubscriptionDueSummary');
  const canSeeInbox = hasPermission(session, 'Notifications.ListUserNotifications');
  const canSeeAudit = hasPermission(session, 'Governance.SearchAuditEvents');
  const canSeePaymentsDue = hasPermission(session, 'Billing.ListPaymentsDue');
  const [overview, billing, inbox, audit, paymentsDue] = await Promise.all([
    serverApiFetch<ApiSchema<'OverviewDashboardDto'>>('/api/v1/reporting/overview'),
    canSeeBilling
      ? serverApiFetch<ReadonlyArray<Subscription>>('/api/v1/billing/subscriptions/due-summary')
      : null,
    canSeeInbox
      ? serverApiFetch<ApiSchema<'NotificationInboxPageDto'>>('/api/v1/notifications?unreadOnly=true&limit=3')
      : null,
    canSeeAudit
      ? serverApiFetch<ApiSchema<'CursorPageOfAuditEventSummaryDto'>>('/api/v1/governance/audit/events?limit=3')
      : null,
    canSeePaymentsDue
      ? serverApiFetch<ApiSchema<'PaymentsDueDto'>>('/api/v1/billing/payments-due')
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
    { label: 'Employees', note: data ? `Active · across ${data.activeDepartmentCount} departments` : '', value: data?.activeEmployeeCount, icon: employeeIcon, size: 18,
      href: hasPermission(session, 'Core.ListEmployees') ? '/core/employees' : null },
    { label: 'External services', note: 'Catalog records · access tracked separately', value: data?.activeServiceCount, icon: serviceIcon, size: 18,
      href: hasPermission(session, 'Access.ListServices') ? '/access/services' : null },
    { label: 'Active subscriptions', note: billing?.data ? `${billing.data.length} total · ${data?.upcomingDueSubscriptionCount ?? '—'} upcoming renewals` : '', value: active?.length, icon: subscriptionIcon, size: 18,
      href: '/billing/subscriptions' },
    { label: 'Monthly reserve', value: active && monthlyReserve(active), icon: wallet, size: 18,
      note: 'Recurring charges spread monthly',
      href: '/billing/subscriptions' }
  ];

  return (
    <div className="eq-overview">
      <PageHeading tag="Workspace / At a glance" title="Your operations, in focus"
        description="Review access checks, planned charges and upcoming renewals.">
        {hasPermission(session, 'Reporting.ExecuteAuthorizedRankedSearch') ? (
          <Link href="/reporting" className="eq-btn no-underline">
            <Image src={downloadIcon} width={16} height={16} unoptimized alt="" /> Reporting &amp; export
          </Link>
        ) : null}
      </PageHeading>
      <WorkspaceDataError error={overview.error} />
      <section aria-label="Operational metrics" className="eq-metrics">
        {metrics.filter((item) => canSeeBilling || item.href !== '/billing/subscriptions').map((item, index) => (
          <div key={item.label} className="eq-panel eq-overview-enter" style={{ animationDelay: (160 + index * 80) + 'ms' }}>
            <div className="flex items-center justify-between gap-3 text-sm text-text-muted">
              {item.label}
              <Image src={item.icon} width={item.size} height={item.size} unoptimized alt="" />
            </div>
            <p className="eq-metric">
              {item.href ? <Link href={item.href}>{String(item.value ?? '—')}</Link> : String(item.value ?? '—')}
            </p>
            <small>{item.note}</small>
          </div>
        ))}
      </section>
      {paymentsDue && <div className="eq-overview-enter mb-5">
        <NeedsPaymentPanel data={paymentsDue.data} error={paymentsDue.error} />
      </div>}
      <div className="eq-overview-enter eq-split eq-priority">
        {canSeeBilling ? (
          <WorkspacePanel title="Needs attention" subtitle="Subscriptions whose due date is not verified."
            action={data && <Badge tone={data.urgentSubscriptions.length ? 'danger' : 'success'}>{data.urgentSubscriptions.length} open items</Badge>}>
            <WorkspaceDataError error={billing?.error ?? null} />
            {data ? (
              <DataTable
                caption="Subscriptions with an unverified due date"
                rows={data.urgentSubscriptions}
                getRowKey={(row) => row.id}
                emptyMessage="Every due date is verified."
                columns={[
                  { key: 'record', header: 'Record / issue', isRowHeader: true,
                    render: (row) => <>{row.serviceName} · {row.businessId}
                      <small className="block text-xs font-normal text-text-muted">
                        {formatCurrency(Number(row.expectedAmount), row.currencyCode)} · {row.verifiedNextDueDate ?? 'Date unverified'}
                      </small></> },
                  { key: 'status', header: 'Status', render: (row) => <DueBadge subscription={row} /> },
                  { key: 'plan', header: 'Plan', render: (row) => row.planName },
                  { key: 'action', header: 'Next action',
                    render: (row) => <Link className="font-semibold text-brand-accent" href={subscriptionHref(row.id)}>{row.verificationStatus === 'Verified' ? 'Review billing' : 'Review date'} →</Link> }
                ]}
              />
            ) : null}
          </WorkspacePanel>
        ) : null}
        {canSeeInbox ? (
          <WorkspacePanel title="Today's worklist" subtitle="Open a task to review the record.">
            <WorkspaceDataError error={inbox?.error ?? null} />
            {inbox?.data?.page.items.length ? (
              <ul className="grid gap-3">
                {inbox.data.page.items.map((item) => (
                  <li key={item.id} className="flex items-start gap-3.5 py-1.5 text-[13px]">
                    <span className="rounded-lg bg-brand-accent/10 p-2">
                      <Image src={item.subjectEntityType === 'Subscription' ? calendarIcon :
                        item.subjectEntityType === 'Employee' ? shield : history} width={18} height={18} alt="" unoptimized />
                    </span>
                    <div>
                    <strong>{item.title}</strong>
                    <p className="mb-1 text-text-muted">{item.message}</p>
                    <Link className="font-semibold text-brand-accent" href={item.actionRoute || '/notifications'}>Review task →</Link>
                    </div>
                  </li>
                ))}
              </ul>
            ) : inbox?.data ? <p className="text-sm text-text-muted">No unread notifications.</p> : null}
          </WorkspacePanel>
        ) : null}
      </div>
      <div className="eq-overview-enter eq-split">
        {canSeeBilling ? (
          <WorkspacePanel title="Renewal timeline" subtitle="Verified dates only"
            action={<Link href="/billing/subscriptions">View subscriptions →</Link>}>
            <WorkspaceDataError error={billing?.error ?? null} />
            {renewals?.length ? (
              <ul className="grid gap-3 sm:grid-cols-3">
                {renewals.map((item) => (
                  <li key={item.id} className="rounded-lg border-t-[3px] border-brand-accent bg-surface-muted p-4 text-sm">
                    <span className="text-[10px] font-semibold text-text-muted uppercase">
                      {daysUntilDate(item.verifiedNextDueDate!) === 0 ? 'Today' : 'In ' + daysUntilDate(item.verifiedNextDueDate!) + ' days'}
                    </span>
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
          <WorkspacePanel title="Recent changes" subtitle="Latest audit events">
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
            <Link href="/governance/audit">Inspect audit trail →</Link>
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
