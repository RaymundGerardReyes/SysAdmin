'use client';

import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { CREDENTIAL_VAULT_URI_REGEX } from '@/features/identity/users/schemas/user-form.schema';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  getServiceAccountById,
  updateServiceAccount,
  type ServiceAccountDto,
  type ServiceAccountUpdatedDto
} from '../api/service-accounts.client';

export interface EditServiceAccountModalProps {
  readonly account: ServiceAccountDto;
  readonly onClose: () => void;
  readonly onUpdated: (updated: ServiceAccountUpdatedDto) => void;
}

export function EditServiceAccountModal({
  account,
  onClose,
  onUpdated
}: EditServiceAccountModalProps) {
  const [displayLabel, setDisplayLabel] = useState(account.displayLabel);
  const [credentialVaultUri, setCredentialVaultUri] = useState(account.credentialVaultRef ?? '');
  const [rowVersion, setRowVersion] = useState(Number(account.rowVersion ?? 1));
  const [loading, setLoading] = useState(false);
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const loadLatest = useCallback(async () => {
    setLoading(true);
    setApiError(null);
    try {
      const detail = await getServiceAccountById(account.id);
      setDisplayLabel(detail.displayLabel);
      setCredentialVaultUri(detail.credentialVaultRef ?? '');
      setRowVersion(Number(detail.rowVersion ?? account.rowVersion ?? 1));
    } catch {
      setDisplayLabel(account.displayLabel);
      setCredentialVaultUri(account.credentialVaultRef ?? '');
      setRowVersion(Number(account.rowVersion ?? 1));
    } finally {
      setLoading(false);
    }
  }, [account]);

  useEffect(() => {
    void loadLatest();
  }, [loadLatest]);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;

    const cleanLabel = displayLabel.trim();
    const cleanVault = credentialVaultUri.trim();
    if (cleanLabel.length < 2) {
      setFieldError('Display label must be at least 2 characters.');
      return;
    }
    if (cleanVault.length > 0 && !CREDENTIAL_VAULT_URI_REGEX.test(cleanVault)) {
      setFieldError('Vault URI must match (dotenvx|vault|env)://[A-Z0-9_-/.]{3,128}.');
      return;
    }

    setFieldError(null);
    setApiError(null);
    setIsSubmitting(true);
    try {
      const updated = await updateServiceAccount(account.id, {
        displayLabel: cleanLabel,
        credentialVaultUri: cleanVault || null,
        expectedRowVersion: rowVersion
      });
      onUpdated(updated);
      onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to update service account.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open
      title={`Edit Service Account — ${account.accountIdentifier}`}
      description="Update display label or rotate vault reference URI (never store raw secrets)."
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      {loading ? (
        <p>Loading latest service account state...</p>
      ) : (
        <form onSubmit={handleSubmit}>
          <OptimisticVersionGuard
            expectedRowVersion={rowVersion}
            hasConflict={Boolean(apiError?.isConcurrencyConflict)}
            onReloadLatest={loadLatest}
          />
          <AccessibleField id="sa-edit-label" label="Display Label" error={fieldError} required>
            {(aria) => <Input {...aria} value={displayLabel} onChange={(e) => setDisplayLabel(e.target.value)} />}
          </AccessibleField>
          <AccessibleField id="sa-edit-vault" label="Credential Vault URI (Optional)" hint="Leave blank for SSO-Federated; format: vault://..., dotenvx://..., env://...">
            {(aria) => <Input {...aria} isCodeOrIdentifier value={credentialVaultUri} onChange={(e) => setCredentialVaultUri(e.target.value)} />}
          </AccessibleField>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
            <Button type="button" disabled={isSubmitting} onClick={onClose}>Cancel</Button>
            <Button type="submit" variant="primary" disabled={isSubmitting}>
              {isSubmitting ? 'Saving...' : 'Save Service Account'}
            </Button>
          </div>
        </form>
      )}
    </ModalDialog>
  );
}
