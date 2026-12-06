import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { BillingDueBadge } from '@/components/status/billing-due-badge';
import { SyncHealthIndicator } from '@/components/status/sync-health-indicator';
import { DataTable } from '@/components/tables/data-table';
import { PageEntrance, StaggerGrid, StaggerItem } from '@/components/motion/page-entrance';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function OverviewPage() {
  const { data } = await serverApiFetch<ApiSchema<'OverviewDashboardDto'>>('/api/v1/reporting/overview');

  const kpis = [
    { label: 'Active Departments', value: data?.activeDepartmentCount ?? 0, href: '/core/departments', alert: false },
    { label: 'Active Employees', value: data?.activeEmployeeCount ?? 0, href: '/core/employees', alert: false },
    { label: 'Managed Services', value: data?.activeServiceCount ?? 0, href: '/access/services', alert: false },
    { label: 'Overdue Subscriptions', value: data?.overdueSubscriptionCount ?? 0, href: '/billing/subscriptions', alert: Number(data?.overdueSubscriptionCount ?? 0) > 0 },
    { label: 'Pending Offboarding Seats', value: data?.offboardedEmployeesWithPendingAccessCount ?? 0, href: '/access/assignments', alert: Number(data?.offboardedEmployeesWithPendingAccessCount ?? 0) > 0 },
    { label: 'Unread Notifications', value: data?.unreadNotificationCount ?? 0, href: '/notifications', alert: false }
  ];

  return (
    <PageEntrance className="flex flex-col gap-6">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0">
          <h1
            id="main-heading"
            tabIndex={-1}
            className="m-0 text-2xl font-semibold tracking-tight text-text-primary"
          >
            EduQuest Operations Overview
          </h1>
          <p className="mt-1 mb-0 text-sm text-text-muted">
            Live operational posture across HR Master, Access Entitlements, Billing Truth, and Registry Sync.
          </p>
        </div>
        <SyncHealthIndicator
          status={data?.loginRegistrySyncStatus ?? 'AwaitingFirstSync'}
          lastObservedAtUtc={data?.lastLoginRegistrySyncAtUtc ?? null}
        />
      </div>

      <StaggerGrid
        ariaLabel="Operational Key Performance Indicators"
        className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6"
      >
        {kpis.map((kpi) => (
          <StaggerItem key={kpi.label}>
            <Link
              href={kpi.href}
              className="group flex h-full flex-col justify-between rounded-xl border border-border-subtle bg-surface-card p-4 text-inherit no-underline shadow-xs transition-[border-color,box-shadow,transform] duration-150 hover:-translate-y-0.5 hover:border-brand-accent/50 hover:shadow-sm"
            >
              <div className="flex items-start justify-between gap-2">
                <span className="text-xs font-medium text-text-muted">{kpi.label}</span>
                <span
                  aria-hidden="true"
                  className="text-xs text-text-muted transition-transform duration-150 group-hover:translate-x-0.5 group-hover:text-brand-accent"
                >
                  →
                </span>
              </div>
              <div
                className={
                  kpi.alert
                    ? 'mt-3 text-3xl font-bold tracking-tight text-status-danger tabular-nums'
                    : 'mt-3 text-3xl font-bold tracking-tight text-text-primary tabular-nums'
                }
              >
                {String(kpi.value)}
              </div>
            </Link>
          </StaggerItem>
        ))}
      </StaggerGrid>

      <DataTable
        caption="Urgent & Unverified Subscriptions"
        rows={data?.urgentSubscriptions ?? []}
        getRowKey={(s) => s.id}
        columns={[
          {
            key: 'sub',
            header: 'Subscription',
            isRowHeader: true,
            render: (s) => (
              <Link
                href={`/billing/subscriptions/${encodeURIComponent(s.id)}`}
                className="font-semibold text-brand-accent hover:underline"
              >
                {s.serviceName} ({s.businessId})
              </Link>
            )
          },
          { key: 'plan', header: 'Plan', render: (s) => s.planName },
          {
            key: 'status',
            header: 'Due Status',
            render: (s) => (
              <BillingDueBadge
                calculatedDueStatus={s.calculatedDueStatus}
                verificationStatus={s.verificationStatus}
                verifiedNextDueDate={s.verifiedNextDueDate}
              />
            )
          }
        ]}
      />
    </PageEntrance>
  );
}
