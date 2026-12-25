'use client';

import { useEffect, useState, type FormEvent } from 'react';
import { Dialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { createServiceAccount } from '../api/service-accounts.client';
import {
  createServiceAccountSchema,
  type CreateServiceAccountFormValues
} from '../schemas/service-account.schema';

type FieldErrors = Partial<Record<keyof CreateServiceAccountFormValues, string>>;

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
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (open) {
      setServiceId(defaultServiceId);
      setFieldErrors({});
      setApiError(null);
    }
  }, [open, defaultServiceId]);

  const clearFieldError = (field: keyof CreateServiceAccountFormValues) => {
    setFieldErrors((prev) => (prev[field] ? { ...prev, [field]: undefined } : prev));
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setFieldErrors({});
    setApiError(null);

    const parsed = createServiceAccountSchema.safeParse({
      serviceId,
      accountIdentifier,
      displayLabel,
      isSharedAccount,
      credentialVaultRef
    });
    if (!parsed.success) {
      const nextErrors: FieldErrors = {};
      for (const issue of parsed.error.issues) {
        const key = issue.path[0] as keyof CreateServiceAccountFormValues | undefined;
        if (key && !nextErrors[key]) {
          nextErrors[key] = issue.message;
        }
      }
      setFieldErrors(nextErrors);
      return;
    }

    setIsSubmitting(true);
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
      window.dispatchEvent(new Event('eduquest:service-accounts-changed'));
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    } finally {
      setIsSubmitting(false);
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
        <AccessibleField id="sa-svc-id" label="Service UUID" error={fieldErrors.serviceId} required>
          {(p) => (
            <Input
              {...p}
              name="serviceId"
              disableAutocorrect
              value={serviceId}
              onChange={(e) => {
                setServiceId(e.target.value);
                clearFieldError('serviceId');
              }}
              required
            />
          )}
        </AccessibleField>
        <AccessibleField id="sa-ident" label="Account Identifier" error={fieldErrors.accountIdentifier} required>
          {(p) => (
            <Input
              {...p}
              name="accountIdentifier"
              disableAutocorrect
              value={accountIdentifier}
              onChange={(e) => {
                setAccountIdentifier(e.target.value);
                clearFieldError('accountIdentifier');
              }}
              required
            />
          )}
        </AccessibleField>
        <AccessibleField id="sa-label" label="Display Label" error={fieldErrors.displayLabel} required>
          {(p) => (
            <Input
              {...p}
              name="displayLabel"
              value={displayLabel}
              onChange={(e) => {
                setDisplayLabel(e.target.value);
                clearFieldError('displayLabel');
              }}
              required
            />
          )}
        </AccessibleField>
        <AccessibleField
          id="sa-vault"
          label="Credential Vault Reference (Optional)"
          hint="Format: vault://VENDOR/ACCOUNT_KEY (leave blank if none)"
          error={fieldErrors.credentialVaultRef}
        >
          {(p) => (
            <Input
              {...p}
              name="credentialVaultRef"
              placeholder="vault://VENDOR/ACCOUNT_KEY"
              disableAutocorrect
              value={credentialVaultRef}
              onChange={(e) => {
                setCredentialVaultRef(e.target.value);
                clearFieldError('credentialVaultRef');
              }}
            />
          )}
        </AccessibleField>
        <div className="mb-4 flex items-center gap-2">
          <input
            id="sa-shared"
            type="checkbox"
            checked={isSharedAccount}
            onChange={(e) => setIsSharedAccount(e.target.checked)}
          />
          <label htmlFor="sa-shared" className="text-sm text-text-primary">
            Shared vendor account (protects active assignees from accidental deactivation)
          </label>
        </div>
        <div className="flex justify-end gap-3">
          <Button type="button" onClick={onClose} disabled={isSubmitting}>
            Cancel
          </Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>
            {isSubmitting ? 'Registering…' : 'Register Service Account'}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}
