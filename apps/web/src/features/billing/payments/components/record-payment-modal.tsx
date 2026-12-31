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
import type { SubscriptionDueSummaryDto } from '../../subscriptions/api/subscriptions.client';
import { recordPaymentTransaction, type PaymentLedgerItemDto } from '../api/payments.client';
import { recordPaymentSchema } from '../schemas/payment.schema';
import { suggestNextDueDate } from '../../subscriptions/billing-cycle';
import { nextDueError, saveNextDue } from '../next-due';
import { NextDueFields, NextDueSaveFailed } from './next-due-fields';

export interface RecordPaymentModalProps {
  subscription: SubscriptionDueSummaryDto;
  entries: readonly PaymentLedgerItemDto[] | null;
  canSetNextDue?: boolean;
  onSubscriptionChanged?: (updated: SubscriptionDueSummaryDto) => void;
  onClose: () => void;
  onRecorded: (entry: PaymentLedgerItemDto) => void;
}

export function RecordPaymentModal({ subscription, entries, canSetNextDue, onSubscriptionChanged, onClose, onRecorded }: RecordPaymentModalProps) {
  const { currencyCode, id: subscriptionId } = subscription;
  const [review, setReview] = useState(false);
  const [saving, setSaving] = useState(false);
  const [amountText, setAmountText] = useState('');
  const [periodStartDate, setPeriodStartDate] = useState('');
  const [periodEndDate, setPeriodEndDate] = useState('');
  const [paidOnDate, setPaidOnDate] = useState('');
  const [paymentMethod, setPaymentMethod] = useState('');
  const [referenceNumber, setReferenceNumber] = useState('');
  const suggestedDueDate = canSetNextDue ? suggestNextDueDate(subscription.verifiedNextDueDate, subscription.cycle) : null;
  const [nextDue, setNextDue] = useState({
    confirmed: false, date: suggestedDueDate ?? '', amount: String(Number(subscription.expectedAmount))
  });
  const [nextDueFailure, setNextDueFailure] = useState<string | null>(null);
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const numericAmount = Number(amountText) || 0;

  const paid = entries?.filter((entry) => entry.subscriptionId === subscriptionId &&
    entry.currencyCode === currencyCode && entry.periodStartDate === periodStartDate && entry.periodEndDate === periodEndDate)
    .reduce((sum, entry) => sum + Math.round(Number(entry.amount) * 100), 0);
  const expected = Math.round(Number(subscription.expectedAmount) * 100);
  const remaining = expected - (paid ?? 0) - Math.round(numericAmount * 100);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (saving) return;
    setFieldError(null);
    setApiError(null);

    const parsed = recordPaymentSchema.safeParse({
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

    const dueError = nextDue.confirmed ? nextDueError(subscription, nextDue) : null;
    if (dueError) {
      setFieldError(dueError);
      return;
    }

    if (!review) {
      setReview(true);
      return;
    }
    setSaving(true);
    try {
      const res = await recordPaymentTransaction({
        businessId: null,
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
        ...parsed.data,
        subscriptionBusinessId: subscription.businessId,
        referenceNumber: parsed.data.referenceNumber || null,
        voidedPaymentId: null,
        voidReason: null,
        recordedAtUtc: new Date().toISOString(),
        recordedByActorId: '',
        id: res.id,
        businessId: res.businessId,
        amount: Number(res.amount ?? parsed.data.amount),
        currencyCode: res.currencyCode,
        paidOnDate: res.paidOnDate,
        entryStatus: res.entryStatus
      });
      if (nextDue.confirmed) {
        // The payment is already permanent here, so a failure below must never lead back to this form.
        const saved = await saveNextDue(subscription, nextDue, res.businessId);
        if (saved.subscription !== subscription) onSubscriptionChanged?.(saved.subscription);
        if (saved.error) {
          setNextDueFailure(saved.error);
          return;
        }
      }
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
      else setFieldError("Could not confirm the entry. Check the ledger before retrying.");
    } finally {
      setSaving(false);
    }
  };

  if (nextDueFailure) return <NextDueSaveFailed reason={nextDueFailure} onClose={onClose} />;

  return (
    <ModalDialog
      open
      title={review ? 'Review payment' : 'Record payment'}
      description={subscription.serviceName + ' · ' + subscription.planName + ' · ' + subscription.businessId}
      onClose={onClose}
      preventCancel={saving}
    >
      <UnderstandableErrorSummary error={apiError} />
      {fieldError && <p className="mb-3 text-status-danger" role="alert">{fieldError}</p>}
      <form onSubmit={handleSubmit}>
        {review ? (
          <div className="grid gap-3" role="status">
            <p className="eq-metric">{formatCurrency(numericAmount, currencyCode)}</p>
            <p>Billing period · {periodStartDate} to {periodEndDate}</p>
            <p>Paid on {paidOnDate} by {paymentMethod}</p>
            <p>Reference · {referenceNumber.trim() || 'None supplied'}</p>
            {nextDue.confirmed && <p>Next due date · {nextDue.date}, {formatCurrency(Number(nextDue.amount), currencyCode)}</p>}
            <p>Confirming adds a permanent ledger entry. Corrections require a void.</p>
          </div>
        ) : <>
        <AccessibleField id="pay-amount" label={`Amount (${currencyCode})`} required>
          {(p) => (
            <Input
              {...p}
              name="amount"
              type="number" min="0.01" step="0.01" inputMode="decimal"
              disableAutocorrect
              value={amountText}
              onChange={(e) => setAmountText(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <div className="grid gap-x-3 sm:grid-cols-2">
          <AccessibleField id="pay-start" label="Period Start" required>
            {(p) => <Input {...p} type="date" name="periodStartDate" value={periodStartDate} onChange={(e) => setPeriodStartDate(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="pay-end" label="Period End" required>
            {(p) => <Input {...p} type="date" name="periodEndDate" value={periodEndDate} onChange={(e) => setPeriodEndDate(e.target.value)} required />}
          </AccessibleField>
        </div>
        <AccessibleField id="pay-paid-on" label="Paid On Date" required>
          {(p) => <Input {...p} type="date" name="paidOnDate" value={paidOnDate} onChange={(e) => setPaidOnDate(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="pay-method" label="Payment Method" required>
          {(p) => <Input {...p} name="paymentMethod" value={paymentMethod} onChange={(e) => setPaymentMethod(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="pay-ref" label="Vendor Invoice / Reference Number">
          {(p) => <Input {...p} name="referenceNumber" disableAutocorrect value={referenceNumber} onChange={(e) => setReferenceNumber(e.target.value)} />}
        </AccessibleField>
        {suggestedDueDate && <NextDueFields currencyCode={currencyCode} value={nextDue} onChange={setNextDue} />}
        </>}
        <div className="my-4 grid gap-2 rounded-lg bg-surface-muted p-4">
          <p>Planned charge · {formatCurrency(expected / 100, currencyCode)}</p>
          {paid === undefined ? <p>Load older payments before reviewing the period balance.</p>
            : periodStartDate && periodEndDate && periodEndDate >= periodStartDate ? <>
              <p>Paid for this exact period · {formatCurrency(paid / 100, currencyCode)}</p>
              <strong>{remaining < 0 ? 'Above planned charge' : 'Remaining after payment'} · {
                formatCurrency(Math.abs(remaining) / 100, currencyCode)}</strong>
            </> : <p>Choose a billing period to preview the balance.</p>}
        </div>
        <div className="flex flex-wrap justify-end gap-3">
          <Button disabled={saving} onClick={onClose}>Cancel</Button>
          {review && <Button disabled={saving} onClick={() => { setReview(false); setApiError(null); }}>Edit payment</Button>}
          <Button key={String(review)} disabled={saving} type="submit" variant="primary">
            {saving ? 'Recording…' : review ? 'Confirm payment' : 'Review payment'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
