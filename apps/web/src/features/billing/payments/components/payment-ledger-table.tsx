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
import { voidPaymentTransaction, type PaymentLedgerItemDto } from '../api/payments.client';
import { RecordPaymentModal } from './record-payment-modal';

export interface PaymentLedgerTableProps {
  readonly subscriptionId: string;
  readonly initialEntries: ReadonlyArray<PaymentLedgerItemDto>;
}

export function PaymentLedgerTable({ subscriptionId, initialEntries }: PaymentLedgerTableProps) {
  const [entries, setEntries] = useState<ReadonlyArray<PaymentLedgerItemDto>>(initialEntries);
  const [isRecordOpen, setIsRecordOpen] = useState(false);
  const [voidTarget, setVoidTarget] = useState<PaymentLedgerItemDto | null>(null);
  const [voidBusinessId, setVoidBusinessId] = useState('PAY-VOID01');
  const [auditReason, setAuditReason] = useState('');
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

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
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBlockEnd: '1rem' }}>
        <p style={{ margin: 0, color: 'var(--text-muted)', fontSize: '0.875rem' }}>
          PostgreSQL role-enforced append-only ledger (<code>REVOKE UPDATE, DELETE, TRUNCATE ON billing.payments</code>).
        </p>
        <Button type="button" variant="primary" onClick={() => setIsRecordOpen(true)}>
          Record Payment
        </Button>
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
          { key: 'paidOn', header: 'Paid Date', render: (p) => formatIsoDate(p.paidOnDate) },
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
              p.entryStatus === 'Recorded' ? (
                <Button
                  type="button"
                  variant="danger"
                  aria-label={`Post compensating void for ${p.businessId}`}
                  onClick={() => setVoidTarget(p)}
                >
                  Post Void Entry
                </Button>
              ) : (
                <span style={{ color: 'var(--text-muted)' }}>Compensated</span>
              )
          }
        ]}
      />

      <RecordPaymentModal
        open={isRecordOpen}
        subscriptionId={subscriptionId}
        onClose={() => setIsRecordOpen(false)}
        onRecorded={(created) =>
          setEntries((prev) => [
            {
              id: created.id,
              businessId: created.businessId,
              subscriptionId,
              subscriptionBusinessId: 'SUB-ACTIVE',
              amount: created.amount,
              currencyCode: created.currencyCode,
              periodStartDate: '2026-11-01',
              periodEndDate: '2026-11-30',
              paidOnDate: created.paidOnDate,
              paymentMethod: 'Corporate Card',
              referenceNumber: null,
              entryStatus: created.entryStatus,
              voidedPaymentId: null,
              voidReason: null,
              recordedAtUtc: new Date().toISOString(),
              recordedByActorId: 'current-admin'
            },
            ...prev
          ])
        }
      />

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
