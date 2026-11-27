import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { BillingDueBadge } from '@/components/status/billing-due-badge';
import { SyncHealthIndicator } from '@/components/status/sync-health-indicator';
import { DataTable } from '@/components/tables/data-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function OverviewPage() {
  const { data } = await serverApiFetch<ApiSchema<'OverviewDashboardDto'>>('/api/v1/reporting/overview');

  const kpis = [
    { label: 'Active Departments', value: String(data?.activeDepartmentCount ?? 0), href: '/core/departments' },
    { label: 'Active Employees', value: String(data?.activeEmployeeCount ?? 0), href: '/core/employees' },
    { label: 'Managed Services', value: String(data?.activeServiceCount ?? 0), href: '/access/services' },
    { label: 'Overdue Subscriptions', value: String(data?.overdueSubscriptionCount ?? 0), href: '/billing/subscriptions' },
    { label: 'Pending Offboarding Seats', value: String(data?.offboardedEmployeesWithPendingAccessCount ?? 0), href: '/access/assignments' },
    { label: 'Unread Notifications', value: String(data?.unreadNotificationCount ?? 0), href: '/notifications' }
  ];

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '1rem', flexWrap: 'wrap', marginBlockEnd: '1.25rem' }}>
        <div>
          <h1 id="main-heading" tabIndex={-1} style={{ margin: 0 }}>
            EduQuest Operations Overview
          </h1>
          <p style={{ margin: '0.25rem 0 0', color: 'var(--text-muted)' }}>
            Live operational posture across HR Master, Access Entitlements, Billing Truth, and Registry Sync.
          </p>
        </div>
        <SyncHealthIndicator
          status={data?.loginRegistrySyncStatus ?? 'AwaitingFirstSync'}
          lastObservedAtUtc={data?.lastLoginRegistrySyncAtUtc ?? null}
        />
      </div>

      <section
        aria-label="Operational Key Performance Indicators"
        style={{
          display: 'grid',
          gridTemplateColumns: 'repeat(auto-fit, minmax(12rem, 1fr))',
          gap: '1rem',
          marginBlockEnd: '1.5rem'
        }}
      >
        {kpis.map((kpi) => (
          <Link
            key={kpi.label}
            href={kpi.href}
            style={{
              display: 'block',
              padding: '1rem',
              borderRadius: '0.75rem',
              border: '1px solid var(--border-subtle)',
              background: 'var(--surface-card)',
              textDecoration: 'none',
              color: 'inherit'
            }}
          >
            <div style={{ fontSize: '0.875rem', color: 'var(--text-muted)' }}>{kpi.label}</div>
            <div style={{ fontSize: '1.75rem', fontWeight: 700, marginBlockStart: '0.25rem' }}>{kpi.value}</div>
          </Link>
        ))}
      </section>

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
              <Link href={`/billing/subscriptions/${encodeURIComponent(s.id)}`}>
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
    </div>
  );
}
