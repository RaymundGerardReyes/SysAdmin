'use client';

import { useState, type FormEvent } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { formatCurrency } from '@/lib/utils/currency';
import { formatIsoDate } from '@/lib/utils/dates';
import type { SubscriptionDueSummaryDto } from '../../subscriptions/api/subscriptions.client';
import { listPaymentHistory, voidPaymentTransaction, type PaymentLedgerItemDto } from '../api/payments.client';
import { RecordPaymentModal } from './record-payment-modal';

export interface PaymentLedgerTableProps {
  readonly subscriptionId: string;
  readonly subscription?: SubscriptionDueSummaryDto;
  readonly canSetNextDue?: boolean;
  readonly nextCursor?: string | null;
  readonly hasMore?: boolean;
  readonly initialEntries: ReadonlyArray<PaymentLedgerItemDto>;
}

export function PaymentLedgerTable({ subscriptionId, initialEntries, subscription: initialSubscription, canSetNextDue, nextCursor, hasMore }: PaymentLedgerTableProps) {
  const [entries, setEntries] = useState<ReadonlyArray<PaymentLedgerItemDto>>(initialEntries);
  const [subscription, setSubscription] = useState(initialSubscription);
  const [cursor, setCursor] = useState(nextCursor);
  const [incomplete, setIncomplete] = useState(hasMore);
  const [loading, setLoading] = useState(false);
  const [isRecordOpen, setIsRecordOpen] = useState(false);
  const [voidTarget, setVoidTarget] = useState<PaymentLedgerItemDto | null>(null);
  const [voidBusinessId, setVoidBusinessId] = useState('PAY-VOID01');
  const [auditReason, setAuditReason] = useState('');
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const loadMore = async () => {
    if (loading || !cursor) return;
    setLoading(true);
    setApiError(null);
    try {
      const page = await listPaymentHistory(subscriptionId, cursor);
      setEntries((prev) => [...prev, ...page.items.filter((item) => !prev.some((p) => p.id === item.id))]);
      setCursor(page.nextCursor);
      setIncomplete(page.hasMore);
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    } finally {
      setLoading(false);
    }
  };

  const handleVoid = async (e: FormEvent) => {
    e.preventDefault();
    if (!voidTarget) return;
    setApiError(null);
    try {
      const res = await voidPaymentTransaction(voidTarget.id, voidBusinessId.trim().toUpperCase(), auditReason.trim());
      setEntries((prev) => [
        {
          id: res.voidEntryId,
          businessId: res.voidBusinessId,
          subscriptionId,
          subscriptionBusinessId: voidTarget.subscriptionBusinessId,
          amount: res.offsettingAmount,
          currencyCode: res.currencyCode,
          periodStartDate: voidTarget.periodStartDate,
          periodEndDate: voidTarget.periodEndDate,
          paidOnDate: voidTarget.paidOnDate,
          paymentMethod: 'CompensatingVoid',
          referenceNumber: voidTarget.businessId,
          entryStatus: res.entryStatus,
          voidedPaymentId: res.originalPaymentId,
          voidReason: auditReason.trim(),
          recordedAtUtc: new Date().toISOString(),
          recordedByActorId: 'current-admin'
        },
        ...prev
      ]);
      setVoidTarget(null);
      setAuditReason('');
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <div>
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2>Payment history</h2>
          <p className="text-text-muted">Entries are permanent. Post a void to correct an existing entry.</p>
        </div>
        {subscription?.verificationStatus === 'Verified' && subscription.verifiedNextDueDate
          ? <Button variant="primary" onClick={() => setIsRecordOpen(true)}>Record Payment</Button>
          : <p>Verify the next due date before recording a payment.</p>}
      </div>
      <UnderstandableErrorSummary error={apiError} />

      <DataTable
        caption="Immutable Subscription Payment Ledger"
        rows={entries}
        getRowKey={(p) => p.id}
        columns={[
          { key: 'bizId', header: 'Entry ID', isRowHeader: true, render: (p) => <code>{p.businessId}</code> },
          {
            key: 'amount',
            header: 'Amount',
            align: 'end',
            render: (p) => formatCurrency(Number(p.amount ?? 0), p.currencyCode)
          },
          {
            key: 'period',
            header: 'Billing Period',
            render: (p) => `${formatIsoDate(p.periodStartDate)} → ${formatIsoDate(p.periodEndDate)}`
          },
          { key: 'paidOn', secondary: true, header: 'Paid Date', render: (p) => formatIsoDate(p.paidOnDate) },
          {
            key: 'status',
            header: 'Ledger Status',
            render: (p) => (
              <Badge variant={p.entryStatus === 'Recorded' ? 'success' : 'warning'}>
                {p.entryStatus}
              </Badge>
            )
          },
          {
            key: 'actions',
            header: 'Compensating Action',
            render: (p) =>
              p.entryStatus === 'Recorded' && !entries.some((v) => v.voidedPaymentId === p.id) ? (
                <Button
                  type="button"
                  variant="danger"
                  aria-label={`Post compensating void for ${p.businessId}`}
                  onClick={() => setVoidTarget(p)}
                >
                  Post compensating void
                </Button>
              ) : (
                <span style={{ color: 'var(--text-muted)' }}>Compensated</span>
              )
          }
        ]}
      />

      {cursor && <Button className="mt-3" disabled={loading} onClick={loadMore}>Load older payments</Button>}
      {isRecordOpen && subscription && <RecordPaymentModal
        subscription={subscription}
        canSetNextDue={canSetNextDue}
        onSubscriptionChanged={setSubscription}
        entries={incomplete ? null : entries}
        onClose={() => setIsRecordOpen(false)}
        onRecorded={(created) => setEntries((prev) => [created, ...prev])}
      />}

      <ModalDialog
        open={voidTarget !== null}
        title="Post Compensating Void Ledger Entry"
        description={voidTarget ? `Offsets payment ${voidTarget.businessId} without mutating original row.` : undefined}
        onClose={() => setVoidTarget(null)}
      >
        <form onSubmit={handleVoid}>
          <AccessibleField id="void-biz-id" label="Compensating Entry ID (PAY-*)" required>
            {(p) => <Input {...p} name="voidBusinessId" disableAutocorrect value={voidBusinessId} onChange={(e) => setVoidBusinessId(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="void-reason" label="Audit Reason" required>
            {(p) => <Input {...p} name="auditReason" value={auditReason} onChange={(e) => setAuditReason(e.target.value)} required />}
          </AccessibleField>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
            <Button type="button" autoFocus onClick={() => setVoidTarget(null)}>
              Cancel
            </Button>
            <Button type="submit" variant="danger">
              Append Compensating Void
            </Button>
          </div>
        </form>
      </ModalDialog>
    </div>
  );
}
