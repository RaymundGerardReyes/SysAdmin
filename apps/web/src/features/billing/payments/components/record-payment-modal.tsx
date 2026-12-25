'use client';

import { useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { formatCurrency } from '@/lib/utils/currency';
import { recordPaymentTransaction } from '../api/payments.client';
import { recordPaymentSchema } from '../schemas/payment.schema';

export interface RecordPaymentModalProps {
  readonly open: boolean;
  readonly subscriptionId: string;
  readonly currencyCode?: string;
  readonly onClose: () => void;
  readonly onRecorded: (entry: {
    id: string;
    businessId: string;
    amount: number;
    currencyCode: string;
    paidOnDate: string;
    entryStatus: string;
  }) => void;
}

export function RecordPaymentModal({
  open,
  subscriptionId,
  currencyCode = 'PHP',
  onClose,
  onRecorded
}: RecordPaymentModalProps) {
  const [businessId, setBusinessId] = useState('PAY-202601');
  const [amountText, setAmountText] = useState('2500');
  const [periodStartDate, setPeriodStartDate] = useState('2026-11-01');
  const [periodEndDate, setPeriodEndDate] = useState('2026-11-30');
  const [paidOnDate, setPaidOnDate] = useState('2026-11-05');
  const [paymentMethod, setPaymentMethod] = useState('Corporate Card');
  const [referenceNumber, setReferenceNumber] = useState('');
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const numericAmount = Number(amountText) || 0;

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setFieldError(null);
    setApiError(null);

    const parsed = recordPaymentSchema.safeParse({
      businessId,
      subscriptionId,
      amount: numericAmount,
      currencyCode,
      periodStartDate,
      periodEndDate,
      paidOnDate,
      paymentMethod,
      referenceNumber
    });

    if (!parsed.success) {
      setFieldError(parsed.error.issues[0]?.message ?? 'Invalid payment entry.');
      return;
    }

    try {
      const res = await recordPaymentTransaction({
        businessId: parsed.data.businessId,
        subscriptionId: parsed.data.subscriptionId,
        amount: parsed.data.amount,
        currencyCode: parsed.data.currencyCode,
        periodStartDate: parsed.data.periodStartDate,
        periodEndDate: parsed.data.periodEndDate,
        paidOnDate: parsed.data.paidOnDate,
        paymentMethod: parsed.data.paymentMethod,
        referenceNumber: parsed.data.referenceNumber || null
      });
      onRecorded({
        id: res.id,
        businessId: res.businessId,
        amount: Number(res.amount ?? parsed.data.amount),
        currencyCode: res.currencyCode,
        paidOnDate: res.paidOnDate,
        entryStatus: res.entryStatus
      });
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <ModalDialog
      open={open}
      title="Record Append-Only Payment Entry"
      description="Ledger rows are immutable once committed; corrections require a compensating void entry."
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <AccessibleField id="pay-biz-id" label="Payment ID (PAY-*)" error={fieldError} required>
          {(p) => <Input {...p} name="businessId" disableAutocorrect value={businessId} onChange={(e) => setBusinessId(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="pay-amount" label={`Amount (${currencyCode})`} required>
          {(p) => (
            <Input
              {...p}
              name="amount"
              inputMode="decimal"
              disableAutocorrect
              value={amountText}
              onChange={(e) => setAmountText(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <div style={{ display: 'grid', gridTemplateColumns: '1fr 1fr', gap: '0.75rem' }}>
          <AccessibleField id="pay-start" label="Period Start" required>
            {(p) => <Input {...p} name="periodStartDate" value={periodStartDate} onChange={(e) => setPeriodStartDate(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="pay-end" label="Period End" required>
            {(p) => <Input {...p} name="periodEndDate" value={periodEndDate} onChange={(e) => setPeriodEndDate(e.target.value)} required />}
          </AccessibleField>
        </div>
        <AccessibleField id="pay-paid-on" label="Paid On Date" required>
          {(p) => <Input {...p} name="paidOnDate" value={paidOnDate} onChange={(e) => setPaidOnDate(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="pay-method" label="Payment Method" required>
          {(p) => <Input {...p} name="paymentMethod" value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="pay-ref" label="Vendor Invoice / Reference Number">
          {(p) => <Input {...p} name="referenceNumber" disableAutocorrect value={referenceNumber} onChange={(e) => setReferenceNumber(e.target.value)} />}
        </AccessibleField>

        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant="primary">
            Record {formatCurrency(numericAmount, currencyCode)}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
