'use client';

import Link from 'next/link';
import { useState } from 'react';
import { BillingDueBadge } from '@/components/status/billing-due-badge';
import { CreatorAttribution } from '@/components/status/creator-attribution';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import type { SubscriptionDueSummaryDto } from '../api/subscriptions.client';
import { ChangeSubscriptionStatusModal } from './change-subscription-status-modal';
import { EditSubscriptionModal } from './edit-subscription-modal';
import { VerifyDueDateModal } from './verify-due-date-modal';
import { PurchaseRequestCard } from '../../purchase-requests/components/purchase-request-card';
import type { PurchaseRequestDetailsDto, PurchaseRequestDto } from '../../purchase-requests/api/purchase-requests.client';

export interface SubscriptionDetailPanelProps {
  readonly initialSubscription: SubscriptionDueSummaryDto;
  readonly purchaseRequest?: { readonly details: PurchaseRequestDetailsDto; readonly canEdit: boolean; readonly canPreview: boolean;
    readonly canRetry?: boolean; readonly requests?: ReadonlyArray<PurchaseRequestDto> | null };
}

export function SubscriptionDetailPanel({ initialSubscription, purchaseRequest }: SubscriptionDetailPanelProps) {
  const [sub, setSub] = useState<SubscriptionDueSummaryDto>(initialSubscription);
  const [editOpen, setEditOpen] = useState(false);
  const [dueOpen, setDueOpen] = useState(false);
  const [statusOpen, setStatusOpen] = useState(false);
  const [lifecycleStatus, setLifecycleStatus] = useState<string>(initialSubscription.subscriptionStatus || 'Active');
  const [statusMessage, setStatusMessage] = useState<string | null>(null);

  return (<>
    <div className="eq-panel">
      <div className="eq-kicker">Subscriptions / {sub.businessId}</div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '1rem', flexWrap: 'wrap' }}>
        <h1 id="main-heading" tabIndex={-1} style={{ margin: 0 }}>
          {sub.serviceName} — {sub.planName}
        </h1>
        <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
          <Button type="button" disabled={lifecycleStatus === 'Cancelled'} onClick={() => setStatusOpen(true)}>
            Change Status
          </Button>
          <Button type="button" disabled={lifecycleStatus !== 'Active'} onClick={() => setDueOpen(true)}>
            Set Due Date
          </Button>
          <Button type="button" variant="primary" onClick={() => setEditOpen(true)}>
            Edit Plan
          </Button>
        </div>
      </div>

      <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap', marginBlock: '0.75rem 1rem' }}>
        <Badge variant={lifecycleStatus === 'Active' ? 'success' : lifecycleStatus === 'Paused' ? 'warning' : 'danger'}>
          {lifecycleStatus}
        </Badge>
        <BillingDueBadge
          calculatedDueStatus={sub.calculatedDueStatus}
          verificationStatus={sub.verificationStatus}
          verifiedNextDueDate={sub.verifiedNextDueDate}
        />
      </div>

      {statusMessage ? <AlertBanner tone="success" title={statusMessage} /> : null}

      <dl
        style={{
          display: 'grid',
          gridTemplateColumns: 'repeat(auto-fit, minmax(12rem, 1fr))',
          gap: '1rem',
          background: 'var(--surface-card)',
          border: '1px solid var(--border-subtle)',
          borderRadius: '0.75rem',
          padding: '1rem'
        }}
      >
        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Subscription ID</dt>
          <dd style={{ margin: '0.25rem 0 0' }}><code>{sub.businessId}</code></dd>
        </div>
        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Related service</dt>
          <dd style={{ margin: '0.25rem 0 0', wordBreak: 'break-all' }}><Link href={'/access/services/' + encodeURIComponent(sub.serviceId)}>{sub.serviceName} →</Link></dd>
        </div>
        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Billing Cycle</dt>
          <dd style={{ margin: '0.25rem 0 0', fontWeight: 600 }}>{sub.cycle}</dd>
        </div>
        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Expected Amount</dt>
          <dd style={{ margin: '0.25rem 0 0', fontWeight: 600 }}>
            {sub.currencyCode} {Number(sub.expectedAmount ?? 0).toFixed(2)}
          </dd>
        </div>
        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Added By</dt>
          <dd style={{ margin: '0.25rem 0 0' }}>
            <CreatorAttribution
              displayName={sub.createdByDisplayName}
              actorId={sub.createdByActorId}
              createdAtUtc={sub.createdAtUtc}
            />
          </dd>
        </div>
        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Row Version</dt>
          <dd style={{ margin: '0.25rem 0 0' }}><code>v{String(sub.rowVersion)}</code></dd>
        </div>
      </dl>

      {editOpen ? (
        <EditSubscriptionModal
          open={editOpen}
          subscription={sub}
          onClose={() => setEditOpen(false)}
          onUpdated={(updated) => {
            setSub((prev) => ({
              ...prev,
              planName: updated.planName,
              cycle: updated.cycle,
              expectedAmount: updated.expectedAmount,
              currencyCode: updated.currencyCode,
              verificationStatus: updated.verificationStatus,
              rowVersion: updated.rowVersion
            }));
            setStatusMessage(
              `Updated plan ${updated.planName} (${updated.cycle}, verification: ${updated.verificationStatus}).`
            );
          }}
        />
      ) : null}
      {dueOpen ? (
        <VerifyDueDateModal
          subscription={sub}
          onClose={() => setDueOpen(false)}
          onVerified={({ subscriptionId: _id, ...updated }) => {
            setSub((prev) => ({ ...prev, ...updated }));
            setStatusMessage(`Next due date set to ${updated.verifiedNextDueDate}.`);
          }}
        />
      ) : null}
      {statusOpen ? (
        <ChangeSubscriptionStatusModal
          open={statusOpen}
          subscription={sub}
          onClose={() => setStatusOpen(false)}
          onChanged={(updated) => {
            setLifecycleStatus(updated.status);
            setSub((prev) => ({ ...prev, subscriptionStatus: updated.status, rowVersion: updated.rowVersion }));
            setStatusMessage(`Changed subscription status to ${updated.status}.`);
          }}
        />
      ) : null}
    </div>
    {purchaseRequest ? <PurchaseRequestCard subscriptionId={sub.id} subscriptionVersion={Number(sub.rowVersion)}
      initialDetails={purchaseRequest.details} canEdit={purchaseRequest.canEdit} canPreview={purchaseRequest.canPreview}
      canRetry={purchaseRequest.canRetry} initialRequests={purchaseRequest.requests} /> : null}
  </>);
}
