'use client';

import { useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { updateVerifiedNextDue, type SubscriptionDueSummaryDto } from '../api/subscriptions.client';
import { verifyDueDateSchema } from '../schemas/subscription.schema';

export interface VerifyDueDateModalProps {
  readonly subscription: SubscriptionDueSummaryDto | null;
  readonly onClose: () => void;
  readonly onVerified: (updated: {
    subscriptionId: string;
    verifiedNextDueDate: string;
    verificationStatus: string;
    calculatedDueStatus: string;
    rowVersion: number;
  }) => void;
}

export function VerifyDueDateModal({
  subscription,
  onClose,
  onVerified
}: VerifyDueDateModalProps) {
  const [dueDate, setDueDate] = useState('');
  const [notes, setNotes] = useState('');
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!subscription) return;
    setFieldError(null);
    setApiError(null);

    const parsed = verifyDueDateSchema.safeParse({
      verifiedNextDueDate: dueDate.trim(),
      verificationStatus: 1,
      verificationNotes: notes.trim() || null,
      expectedRowVersion: Number(subscription.rowVersion ?? 1)
    });

    if (!parsed.success) {
      setFieldError(parsed.error.issues[0]?.message ?? 'Invalid due date.');
      return;
    }

    try {
      const res = await updateVerifiedNextDue(subscription.id, parsed.data);
      onVerified({
        subscriptionId: res.subscriptionId,
        verifiedNextDueDate: res.verifiedNextDueDate,
        verificationStatus: res.verificationStatus,
        calculatedDueStatus: res.calculatedDueStatus,
        rowVersion: Number(res.rowVersion ?? 2)
      });
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <ModalDialog
      open={subscription !== null}
      title="Verify Vendor Next Billing Due Date"
      description={
        subscription ? `${subscription.serviceName} — ${subscription.planName} (${subscription.businessId})` : undefined
      }
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <AccessibleField
          id="verify-due-date"
          label="Verified Next Due Date (YYYY-MM-DD)"
          hint="Confirmed directly against vendor billing invoice or portal."
          error={fieldError}
          required
        >
          {(p) => (
            <Input
              {...p}
              type="date" name="verifiedNextDueDate"
              disableAutocorrect
              value={dueDate}
              onChange={(e) => setDueDate(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <AccessibleField id="verify-due-notes" label="Verification Evidence">
          {(p) => <Input {...p} name="notes" value={notes} onChange={(e) => setNotes(e.target.value)} />}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant="primary">
            Confirm Verified Due Date
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
