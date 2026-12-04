'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  changeSubscriptionStatus,
  type SubscriptionDueSummaryDto,
  type SubscriptionStatusChangedDto
} from '../api/subscriptions.client';

const STATUS_OPTIONS = [
  { value: '1', label: 'Active' },
  { value: '2', label: 'Paused' },
  { value: '3', label: 'Cancelled (Terminal)' }
];

export interface ChangeSubscriptionStatusModalProps {
  readonly open: boolean;
  readonly subscription: SubscriptionDueSummaryDto;
  readonly onClose: () => void;
  readonly onChanged: (updated: SubscriptionStatusChangedDto) => void;
}

export function ChangeSubscriptionStatusModal({
  open,
  subscription,
  onClose,
  onChanged
}: ChangeSubscriptionStatusModalProps) {
  const [newStatus, setNewStatus] = useState<string>('2');
  const [auditReason, setAuditReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;

    const trimmed = auditReason.trim();
    if (trimmed.length < 10) {
      setReasonError('Enter an audit reason of at least 10 characters.');
      return;
    }

    setReasonError(null);
    setApiError(null);
    setIsSubmitting(true);
    try {
      const updated = await changeSubscriptionStatus(subscription.id, {
        newStatus: Number(newStatus) as 1 | 2 | 3,
        expectedRowVersion: Number(subscription.rowVersion ?? 1),
        auditReason: trimmed
      });
      onChanged(updated);
      onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to change subscription status.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={open}
      title="Change Subscription Status"
      description={`${subscription.serviceName} — ${subscription.planName}`}
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      {newStatus === '3' ? (
        <AlertBanner tone="warning" title="Cancelled is terminal">
          Cancelling this subscription permanently blocks new payments and cannot be undone.
        </AlertBanner>
      ) : null}
      <form onSubmit={handleSubmit}>
        <AccessibleField id="sub-status-select" label="Target Status" required>
          {(p) => (
            <Select
              {...p}
              name="newStatus"
              value={newStatus}
              options={STATUS_OPTIONS}
              onChange={(e) => setNewStatus(e.target.value)}
            />
          )}
        </AccessibleField>
        <AccessibleField id="sub-status-reason" label="Audit Reason" hint="Minimum 10 characters" error={reasonError} required>
          {(p) => (
            <Input
              {...p}
              name="auditReason"
              value={auditReason}
              onChange={(e) => {
                setAuditReason(e.target.value);
                if (reasonError) setReasonError(null);
              }}
              required
            />
          )}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" disabled={isSubmitting} onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant={newStatus === '3' ? 'danger' : 'primary'} disabled={isSubmitting}>
            {isSubmitting ? 'Updating...' : 'Apply Status'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
