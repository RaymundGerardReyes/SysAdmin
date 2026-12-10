'use client';

import Link from 'next/link';
import { useState } from 'react';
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
  const activeSubscriptions = subscriptions.filter((item) => item.subscriptionStatus === 'Active');
  const metrics = [
    { label: 'Active subscriptions', count: activeSubscriptions.length },
    { label: 'Overdue', count: activeSubscriptions.filter((item) => item.calculatedDueStatus === 'Overdue').length },
    { label: 'Needs verification', count: activeSubscriptions.filter((item) => item.verificationStatus !== 'Verified').length }
  ];
  const statusOptions = Array.from(new Set(subscriptions.map((item) => item.calculatedDueStatus)));
  const filtered = subscriptions.filter((item) =>
    (!dueStatus || item.calculatedDueStatus === dueStatus) &&
    [item.serviceName, item.businessId, item.planName].some((value) => value.toLowerCase().includes(query.trim().toLowerCase()))
  );

  return (
    <div className="eq-screen">
      <div style={{ display: 'flex', justifyContent: 'flex-end', marginBlockEnd: '1rem' }}>
        <Button type="button" variant="primary" onClick={() => setIsCreateOpen(true)}>
          Register Subscription
        </Button>
      </div>
      <div className="grid gap-4 sm:grid-cols-3">
        {metrics.map(({ label, count }) => (
          <div key={label} className="eq-panel">
            <p className="text-sm text-text-muted">{label}</p>
            <p className="mt-2 text-3xl font-bold tabular-nums">{count}</p>
          </div>
        ))}
      </div>
      <div className="eq-panel flex flex-wrap gap-4">
        <label className="grid min-w-0 flex-1 gap-1 text-sm">
          Search by service or subscription ID
          <input className="eq-input" type="search" value={query} onChange={(event) => setQuery(event.target.value)} />
        </label>
        <label className="grid gap-1 text-sm">
          Due status
          <select className="eq-select" value={dueStatus} onChange={(event) => setDueStatus(event.target.value)}>
            <option value="">All statuses</option>
            {statusOptions.map((option) => <option key={option}>{option}</option>)}
          </select>
        </label>
      </div>
      <DataTable
        caption="Subscription Billing & Due-Date Truth Monitor"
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
          { key: 'cycle', header: 'Cycle', render: (s) => s.cycle },
          {
            key: 'amount',
            header: 'Expected Amount',
            align: 'end',
            render: (s) => formatCurrency(Number(s.expectedAmount ?? 0), s.currencyCode)
          },
          {
            key: 'verification',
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
            key: 'addedBy',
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

      <VerifyDueDateModal
        subscription={verifyTarget}
        onClose={() => setVerifyTarget(null)}
        onVerified={(u) =>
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
          )
        }
      />

      <CreateSubscriptionModal
        open={isCreateOpen}
        onClose={() => setIsCreateOpen(false)}
        onCreated={(created) =>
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
          ])
        }
      />
    </div>
  );
}
