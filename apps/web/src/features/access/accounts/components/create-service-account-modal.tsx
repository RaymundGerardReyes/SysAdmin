'use client';

import { useState, type FormEvent } from 'react';
import { Dialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { createServiceAccount } from '../api/service-accounts.client';
import { createServiceAccountSchema } from '../schemas/service-account.schema';

export interface CreateServiceAccountModalProps {
  readonly open: boolean;
  readonly defaultServiceId?: string;
  readonly onClose: () => void;
  readonly onCreated: (created: {
    id: string;
    serviceId: string;
    accountIdentifier: string;
    displayLabel: string;
    isSharedAccount: boolean;
    externalStatus: string;
    verificationStatus: string;
    rowVersion: number;
  }) => void;
}

export function CreateServiceAccountModal({
  open,
  defaultServiceId = '',
  onClose,
  onCreated
}: CreateServiceAccountModalProps) {
  const [serviceId, setServiceId] = useState(defaultServiceId);
  const [accountIdentifier, setAccountIdentifier] = useState('');
  const [displayLabel, setDisplayLabel] = useState('');
  const [isSharedAccount, setIsSharedAccount] = useState(false);
  const [credentialVaultRef, setCredentialVaultRef] = useState('');
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setFieldError(null);
    setApiError(null);

    const parsed = createServiceAccountSchema.safeParse({
      serviceId,
      accountIdentifier,
      displayLabel,
      isSharedAccount,
      credentialVaultRef
    });
    if (!parsed.success) {
      setFieldError(parsed.error.issues[0]?.message ?? 'Invalid service account input.');
      return;
    }

    try {
      const res = await createServiceAccount({
        serviceId: parsed.data.serviceId,
        accountIdentifier: parsed.data.accountIdentifier,
        displayLabel: parsed.data.displayLabel,
        isSharedAccount: parsed.data.isSharedAccount,
        credentialVaultRef: parsed.data.credentialVaultRef || null
      });
      onCreated({
        id: res.id,
        serviceId: res.serviceId,
        accountIdentifier: res.accountIdentifier,
        displayLabel: res.displayLabel,
        isSharedAccount: res.isSharedAccount,
        externalStatus: res.externalStatus,
        verificationStatus: res.verificationStatus,
        rowVersion: Number(res.rowVersion ?? 1)
      });
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <Dialog
      open={open}
      onClose={onClose}
      title="Register Vendor Service Account"
      description="Store non-secret vault pointers only (vault://, dotenvx://, or env://)."
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit} noValidate>
        <AccessibleField id="sa-svc-id" label="Service UUID" error={fieldError} required>
          {(p) => <Input {...p} name="serviceId" disableAutocorrect value={serviceId} onChange={(e) => setServiceId(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="sa-ident" label="Account Identifier" required>
          {(p) => <Input {...p} name="accountIdentifier" disableAutocorrect value={accountIdentifier} onChange={(e) => setAccountIdentifier(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="sa-label" label="Display Label" required>
          {(p) => <Input {...p} name="displayLabel" value={displayLabel} onChange={(e) => setDisplayLabel(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="sa-vault" label="Credential Vault Reference (Optional)" hint="Format: vault://VENDOR/ACCOUNT_KEY">
          {(p) => <Input {...p} name="credentialVaultRef" disableAutocorrect value={credentialVaultRef} onChange={(e) => setCredentialVaultRef(e.target.value)} />}
        </AccessibleField>
        <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBlockEnd: '1rem' }}>
          <input id="sa-shared" type="checkbox" checked={isSharedAccount} onChange={(e) => setIsSharedAccount(e.target.checked)} />
          <label htmlFor="sa-shared">Shared vendor account (protects active assignees from accidental deactivation)</label>
        </div>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="primary">Register Service Account</Button>
        </div>
      </form>
    </Dialog>
  );
}
