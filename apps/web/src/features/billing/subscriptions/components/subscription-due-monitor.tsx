'use client';

import Link from 'next/link';
import { useState } from 'react';
import { monthlyReserve } from '../monthly-reserve';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
import { DataTable } from '@/components/tables/data-table';
import { BillingDueBadge } from '@/components/status/billing-due-badge';
import { CreatorAttribution } from '@/components/status/creator-attribution';
import { VerificationStatusBadge } from '@/components/status/verification-status-badge';
import { Button } from '@/components/ui/button';
import { formatCurrency } from '@/lib/utils/currency';
import type { SubscriptionDueSummaryDto } from '../api/subscriptions.client';
import { CreateSubscriptionModal } from './create-subscription-modal';
import { VerifyDueDateModal } from './verify-due-date-modal';

export interface SubscriptionDueMonitorProps {
  readonly initialSubscriptions: ReadonlyArray<SubscriptionDueSummaryDto>;
}

export function SubscriptionDueMonitor({ initialSubscriptions }: SubscriptionDueMonitorProps) {
  const [subscriptions, setSubscriptions] =
    useState<ReadonlyArray<SubscriptionDueSummaryDto>>(initialSubscriptions);
  const [verifyTarget, setVerifyTarget] = useState<SubscriptionDueSummaryDto | null>(null);
  const [isCreateOpen, setIsCreateOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [dueStatus, setDueStatus] = useState('');
  const [cycle, setCycle] = useState('');
  const clear = () => { setQuery(''); setCycle(''); setDueStatus(''); };
  const matches = subscriptions.filter((item) =>
    (!cycle || item.cycle === cycle) && [item.serviceName, item.businessId, item.planName]
      .some((value) => value.toLowerCase().includes(query.trim().toLowerCase()))
  );
  const active = matches.filter((item) => item.subscriptionStatus === 'Active');
  const metrics = [
    ['Active subscriptions', active.length],
    ['Overdue', active.filter((item) => item.calculatedDueStatus === 'Overdue').length],
    ['Needs verification', active.filter((item) => item.verificationStatus !== 'Verified').length],
    ['Monthly reserve', monthlyReserve(active)]
  ];
  const filtered = matches.filter((item) => !dueStatus || item.calculatedDueStatus === dueStatus);
  const statuses = Array.from(new Set(matches.map((item) => item.calculatedDueStatus)));
  return (
    <div className="eq-screen">
      <div className="eq-metrics">
        {metrics.map(([label, count]) => (
          <div key={label} className="eq-panel">
            <p className="text-text-muted">{label}</p>
            <p className="eq-metric">{count}</p>
          </div>
        ))}
      </div>
      <div className="eq-panel eq-register">
        <div className="flex flex-wrap items-center justify-between gap-3">
          <h2>Subscription register</h2>
          <Button variant="primary" onClick={() => setIsCreateOpen(true)}>Register Subscription</Button>
        </div>
        <FilterToolbar searchLabel="Search by service, plan or subscription ID" query={query}
          onQueryChange={(value) => { setQuery(value); setDueStatus(''); }} onReset={clear}
          extraControls={<label className="grid gap-1">Billing cycle
            <select className="eq-select" value={cycle} onChange={(e) => { setCycle(e.target.value); setDueStatus(''); }}>
              <option value="">All cycles</option>
              {Array.from(new Set(subscriptions.map((item) => item.cycle))).map((value) => <option key={value}>{value}</option>)}
            </select>
          </label>} />
        <div className="flex flex-wrap gap-2" role="group" aria-label="Due status">
          {['', ...statuses].map((status) => (
            <Button key={status} aria-pressed={dueStatus === status} variant={dueStatus === status ? 'primary' : 'secondary'}
              onClick={() => setDueStatus(status)}>
              {status || 'All'} · {matches.filter((s) => !status || s.calculatedDueStatus === status).length}
            </Button>
          ))}
        </div>
        <DataTable
          caption="Subscription billing and due dates"
          rows={filtered}
          getRowKey={(s) => s.id}
          columns={[
            {
              key: 'service',
              header: 'Subscription',
              isRowHeader: true,
              render: (s) => (
                <Link href={`/billing/subscriptions/${encodeURIComponent(s.id)}`}>
                  {s.serviceName} — {s.planName} ({s.businessId})
                </Link>
              )
            },
            { key: 'cycle', secondary: true, header: 'Cycle', render: (s) => s.cycle },
            {
              key: 'amount',
              header: 'Expected Amount',
              align: 'end',
              render: (s) => formatCurrency(Number(s.expectedAmount ?? 0), s.currencyCode)
            },
            {
              key: 'verification', secondary: true,
              header: 'Verification',
              render: (s) => <VerificationStatusBadge status={s.verificationStatus} />
            },
            {
              key: 'dueStatus',
              header: 'Calculated Due State',
              render: (s) => (
                <BillingDueBadge
                  calculatedDueStatus={s.calculatedDueStatus}
                  verificationStatus={s.verificationStatus}
                  verifiedNextDueDate={s.verifiedNextDueDate}
                />
              )
            },
            {
              key: 'addedBy', secondary: true,
              header: 'Added By',
              render: (s) => (
                <CreatorAttribution
                  displayName={s.createdByDisplayName}
                  actorId={s.createdByActorId}
                  createdAtUtc={s.createdAtUtc}
                />
              )
            },
            {
              key: 'actions',
              header: 'Billing Actions',
              render: (s) => (
                <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                  <Button
                    type="button"
                    aria-label={`Verify due date for ${s.businessId}`}
                    onClick={() => setVerifyTarget(s)}
                  >
                    Verify Due Date
                  </Button>
                  <Link
                    href={`/billing/subscriptions/${encodeURIComponent(s.id)}/payments`}
                    className="eq-btn"
                    style={{ textDecoration: 'none' }}
                  >
                    Ledger
                  </Link>
                </div>
              )
            }
          ]}
        />

      </div>
      <VerifyDueDateModal key={verifyTarget?.id}
        subscription={verifyTarget}
        onClose={() => setVerifyTarget(null)}
        onVerified={(u) => {
          setDueStatus('');
          setSubscriptions((prev) =>
            prev.map((s) =>
              s.id === u.subscriptionId
                ? {
                    ...s,
                    verifiedNextDueDate: u.verifiedNextDueDate,
                    verificationStatus: u.verificationStatus,
                    calculatedDueStatus: u.calculatedDueStatus,
                    rowVersion: u.rowVersion
                  }
                : s
            )
          );
        }}
      />

      {isCreateOpen && <CreateSubscriptionModal open
        onClose={() => setIsCreateOpen(false)}
        onCreated={(created) => {
          clear();
          setSubscriptions((prev) => [
            {
              id: created.id,
              businessId: created.businessId,
              serviceId: created.serviceId,
              serviceName: created.serviceName,
              planName: created.planName,
              cycle: created.cycle,
              expectedAmount: created.expectedAmount,
              currencyCode: created.currencyCode,
              subscriptionStatus: 'Active',
              verificationStatus: created.verificationStatus,
              verifiedNextDueDate: null,
              calculatedDueStatus: 'Unverified',
              rowVersion: created.rowVersion,
              createdByActorId: created.createdByActorId,
              createdByDisplayName: created.createdByDisplayName,
              createdAtUtc: created.createdAtUtc
            },
            ...prev
          ]);
        }}
      />}
    </div>
  );
}
