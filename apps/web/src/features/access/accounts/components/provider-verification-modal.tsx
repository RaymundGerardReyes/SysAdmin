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
      title="Confirm login works"
      description={account ? `Sign in to ${account.serviceName} as ${account.accountIdentifier}, then record what happened.` : undefined}
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <AccessibleField id="prov-ver-status" label="What happened?" required>
          {(p) => (
            <Select
              {...p}
              name="verificationStatus"
              value={statusCode}
              onChange={(e) => setStatusCode(e.target.value)}
              options={[
                { value: '1', label: 'It works: I signed in successfully' },
                { value: '2', label: 'It did not work' },
                { value: '3', label: 'The last check is out of date' }
              ]}
            />
          )}
        </AccessibleField>
        <AccessibleField id="prov-ver-notes" label="Notes (optional)">
          {(p) => <Input {...p} name="notes" value={notes} onChange={(e) => setNotes(e.target.value)} />}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant="primary">
            Save result
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
