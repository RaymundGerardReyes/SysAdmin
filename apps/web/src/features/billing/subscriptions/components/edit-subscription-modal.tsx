'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  updateSubscription,
  type BillingCycle,
  type SubscriptionDueSummaryDto,
  type SubscriptionUpdatedDto
} from '../api/subscriptions.client';

const CYCLE_TO_CODE: Record<string, '1' | '2' | '3' | '4'> = {
  Monthly: '1',
  Quarterly: '2',
  Annual: '3',
  OneTime: '4'
};

export interface EditSubscriptionModalProps {
  readonly open: boolean;
  readonly subscription: SubscriptionDueSummaryDto;
  readonly onClose: () => void;
  readonly onUpdated: (updated: SubscriptionUpdatedDto) => void;
}

export function EditSubscriptionModal({
  open,
  subscription,
  onClose,
  onUpdated
}: EditSubscriptionModalProps) {
  const initialCycleCode = CYCLE_TO_CODE[subscription.cycle] ?? '1';
  const [planName, setPlanName] = useState(subscription.planName);
  const [cycleCode, setCycleCode] = useState<'1' | '2' | '3' | '4'>(initialCycleCode);
  const [expectedAmount, setExpectedAmount] = useState(String(subscription.expectedAmount ?? 0));
  const [currencyCode, setCurrencyCode] = useState(subscription.currencyCode);
  const [validationError, setValidationError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const rowVersion = Number(subscription.rowVersion ?? 1);
  const cycleChanged = cycleCode !== initialCycleCode;

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;

    const amountNum = Number(expectedAmount);
    const cleanCurrency = currencyCode.trim().toUpperCase();
    if (planName.trim().length < 2) {
      setValidationError('Plan name must be at least 2 characters.');
      return;
    }
    if (!Number.isFinite(amountNum) || amountNum < 0) {
      setValidationError('Expected amount must be a valid non-negative number.');
      return;
    }
    if (!/^[A-Z]{3}$/.test(cleanCurrency)) {
      setValidationError('Currency code must be a 3-letter ISO code (e.g., USD, PHP).');
      return;
    }

    setValidationError(null);
    setApiError(null);
    setIsSubmitting(true);
    try {
      const updated = await updateSubscription(subscription.id, {
        planName: planName.trim(),
        cycle: Number(cycleCode) as BillingCycle,
        expectedAmount: amountNum,
        currencyCode: cleanCurrency,
        expectedRowVersion: rowVersion
      });
      onUpdated(updated);
      onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to update subscription plan.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={open}
      title={`Edit Plan — ${subscription.businessId}`}
      description={`${subscription.serviceName}`}
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      {cycleChanged ? (
        <AlertBanner tone="warning" title="Billing Cycle Change Resets Verification">
          Changing the billing cycle automatically resets <strong>Verification Status</strong> to{' '}
          <strong>Unverified</strong> until the next due date is re-verified.
        </AlertBanner>
      ) : null}
      <form onSubmit={handleSubmit}>
        <OptimisticVersionGuard
          expectedRowVersion={rowVersion}
          hasConflict={Boolean(apiError?.isConcurrencyConflict)}
        />
        <AccessibleField id="sub-edit-plan" label="Plan Name" error={validationError} required>
          {(aria) => <Input {...aria} value={planName} onChange={(e) => setPlanName(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="sub-edit-cycle" label="Billing Cycle" required>
          {(aria) => (
            <Select
              {...aria}
              value={cycleCode}
              onChange={(e) => setCycleCode(e.target.value as '1' | '2' | '3' | '4')}
              options={[
                { value: '1', label: 'Monthly (1)' },
                { value: '2', label: 'Quarterly (2)' },
                { value: '3', label: 'Annual (3)' },
                { value: '4', label: 'OneTime (4)' }
              ]}
            />
          )}
        </AccessibleField>
        <AccessibleField id="sub-edit-amount" label="Expected Amount" required>
          {(aria) => (
            <Input
              {...aria}
              type="number"
              step="0.01"
              min="0"
              value={expectedAmount}
              onChange={(e) => setExpectedAmount(e.target.value)}
            />
          )}
        </AccessibleField>
        <AccessibleField id="sub-edit-currency" label="Currency Code" hint="3-letter ISO code (USD, PHP)" required>
          {(aria) => <Input {...aria} isCodeOrIdentifier value={currencyCode} onChange={(e) => setCurrencyCode(e.target.value)} />}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
          <Button type="button" disabled={isSubmitting} onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>
            {isSubmitting ? 'Saving...' : 'Save Plan'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
