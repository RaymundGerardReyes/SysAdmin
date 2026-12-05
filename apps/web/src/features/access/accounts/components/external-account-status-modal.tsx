'use client';

import { useState, type FormEvent } from 'react';
import { Dialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { EXTERNAL_ACCOUNT_STATUS_OPTIONS } from '@/lib/enums';
import { updateExternalAccountStatus, type ServiceAccountDto } from '../api/service-accounts.client';

export interface ExternalAccountStatusModalProps {
  readonly account: ServiceAccountDto | null;
  readonly onClose: () => void;
  readonly onUpdated: (id: string, externalStatus: string, rowVersion: number) => void;
}

export function ExternalAccountStatusModal({ account, onClose, onUpdated }: ExternalAccountStatusModalProps) {
  const [newStatus, setNewStatus] = useState('2');
  const [auditReason, setAuditReason] = useState('');
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [submitting, setSubmitting] = useState(false);

  if (!account) return null;

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setApiError(null);
    setSubmitting(true);
    try {
      const res = await updateExternalAccountStatus(account.id, {
        newStatus: Number(newStatus) as 1 | 2 | 3 | 4,
        auditReason: auditReason.trim() || null,
        expectedRowVersion: Number(account.rowVersion ?? 1)
      });
      onUpdated(res.serviceAccountId, res.externalStatus, Number(res.rowVersion ?? Number(account.rowVersion ?? 1) + 1));
      setAuditReason('');
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Dialog
      open
      onClose={onClose}
      title="Change External Account Status"
      description={`Update provider lifecycle state for ${account.accountIdentifier}. Shared accounts with active seats are protected against deactivation.`}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <OptimisticVersionGuard
          expectedRowVersion={Number(account.rowVersion ?? 1)}
          hasConflict={Boolean(apiError?.isConcurrencyConflict)}
        />
        <AccessibleField id="ext-acc-status" label="Target External Status" required>
          {(p) => (
            <Select
              {...p}
              name="newStatus"
              value={newStatus}
              onChange={(e) => setNewStatus(e.target.value)}
              options={[...EXTERNAL_ACCOUNT_STATUS_OPTIONS]}
            />
          )}
        </AccessibleField>
        <AccessibleField id="ext-acc-reason" label="Audit Reason" required>
          {(p) => (
            <Input
              {...p}
              name="auditReason"
              value={auditReason}
              onChange={(e) => setAuditReason(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" disabled={submitting}>
            {submitting ? 'Updating...' : 'Save Status'}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}
