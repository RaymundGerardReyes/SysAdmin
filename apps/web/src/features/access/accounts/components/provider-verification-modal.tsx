'use client';

import { useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { recordProviderVerification, type ServiceAccountDto } from '../api/service-accounts.client';

export interface ProviderVerificationModalProps {
  readonly account: ServiceAccountDto | null;
  readonly onClose: () => void;
  readonly onVerified: (accountId: string, verificationStatus: string, externalStatus: string, rowVersion: number) => void;
}

export function ProviderVerificationModal({
  account,
  onClose,
  onVerified
}: ProviderVerificationModalProps) {
  const [statusCode, setStatusCode] = useState('1');
  const [notes, setNotes] = useState('');
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!account) return;
    setApiError(null);

    try {
      const res = await recordProviderVerification(account.id, {
        verificationStatus: Number(statusCode),
        verificationNotes: notes.trim() || null,
        expectedRowVersion: Number(account.rowVersion ?? 1)
      });
      onVerified(account.id, res.verificationStatus, res.externalStatus, Number(res.rowVersion ?? 2));
      setNotes('');
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <ModalDialog
      open={account !== null}
      title="Record Provider Account Verification"
      description={account ? `Account identifier: ${account.accountIdentifier}` : undefined}
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <AccessibleField id="prov-ver-status" label="Provider Verification Outcome" required>
          {(p) => (
            <Select
              {...p}
              name="verificationStatus"
              value={statusCode}
              onChange={(e) => setStatusCode(e.target.value)}
              options={[
                { value: '1', label: 'Verified Active in Vendor Portal' },
                { value: '2', label: 'Verification Failed / Drift Detected' },
                { value: '3', label: 'Stale Evidence' }
              ]}
            />
          )}
        </AccessibleField>
        <AccessibleField id="prov-ver-notes" label="Verification Evidence Notes">
          {(p) => <Input {...p} name="notes" value={notes} onChange={(e) => setNotes(e.target.value)} />}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant="primary">
            Save Verification
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
