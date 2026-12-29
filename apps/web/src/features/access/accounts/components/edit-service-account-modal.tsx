'use client';

import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { PasswordInput } from '@/components/ui/password-input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  getServiceAccountById,
  updateServiceAccount,
  type ServiceAccountDto,
  type ServiceAccountUpdatedDto
} from '../api/service-accounts.client';
import { MAX_PASSWORD_LENGTH } from '../schemas/service-account.schema';

export interface EditServiceAccountModalProps {
  readonly account: ServiceAccountDto;
  readonly onClose: () => void;
  readonly onUpdated: (updated: ServiceAccountUpdatedDto, passwordChanged: boolean) => void;
}

export function EditServiceAccountModal({ account, onClose, onUpdated }: EditServiceAccountModalProps) {
  const [displayLabel, setDisplayLabel] = useState(account.displayLabel);
  const [hasStoredPassword, setHasStoredPassword] = useState(account.hasStoredPassword ?? false);
  const [newPassword, setNewPassword] = useState('');
  const [removePassword, setRemovePassword] = useState(false);
  const [rowVersion, setRowVersion] = useState(Number(account.rowVersion ?? 1));
  const [loading, setLoading] = useState(false);
  const [labelError, setLabelError] = useState<string | null>(null);
  const [passwordError, setPasswordError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const loadLatest = useCallback(async () => {
    setLoading(true);
    setApiError(null);
    try {
      const detail = await getServiceAccountById(account.id);
      setDisplayLabel(detail.displayLabel);
      setHasStoredPassword(detail.hasStoredPassword);
      setRowVersion(Number(detail.rowVersion ?? account.rowVersion ?? 1));
    } catch {
      setDisplayLabel(account.displayLabel);
      setHasStoredPassword(account.hasStoredPassword ?? false);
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
    const nextLabelError = cleanLabel.length < 2 ? 'Enter at least 2 characters.' : null;
    const nextPasswordError = newPassword.length > 0 && newPassword.trim().length === 0
      ? 'A password cannot be only spaces.'
      : newPassword.length > MAX_PASSWORD_LENGTH ? `Use ${MAX_PASSWORD_LENGTH} characters or fewer.` : null;
    setLabelError(nextLabelError);
    setPasswordError(nextPasswordError);
    if (nextLabelError || nextPasswordError) return;

    setApiError(null);
    setIsSubmitting(true);
    try {
      const updated = await updateServiceAccount(account.id, {
        displayLabel: cleanLabel,
        newPassword: removePassword ? null : newPassword || null,
        removePassword,
        expectedRowVersion: rowVersion
      });
      onUpdated(updated, removePassword || newPassword.length > 0);
      onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'The login could not be updated.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open
      title="Edit login details"
      description={`${account.accountIdentifier} · ${account.serviceName}`}
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      {loading ? (
        <p>Loading the latest details...</p>
      ) : (
        <form onSubmit={handleSubmit} noValidate autoComplete="off">
          <OptimisticVersionGuard
            expectedRowVersion={rowVersion}
            hasConflict={Boolean(apiError?.isConcurrencyConflict)}
            onReloadLatest={loadLatest}
          />
          <AccessibleField id="sa-edit-label" label="Name for this login" error={labelError} required>
            {(aria) => <Input {...aria} value={displayLabel} onChange={(e) => setDisplayLabel(e.target.value)} />}
          </AccessibleField>
          <AccessibleField id="sa-edit-password" label={hasStoredPassword ? 'New password' : 'Password'} error={passwordError}
            hint={hasStoredPassword
              ? 'A password is saved. Leave this blank to keep it. Saving a new one cancels links already sent for the old one.'
              : 'No password is saved. Add one to send sign-in details to employees, or leave it blank for company sign-in (SSO).'}>
            {(aria) => <PasswordInput {...aria} name="servicePassword" disabled={removePassword}
              value={removePassword ? '' : newPassword} onChange={(e) => setNewPassword(e.target.value)} />}
          </AccessibleField>
          <p className="mb-4 text-xs text-text-muted">
            This only updates EduQuest. Change the password on the {account.serviceName} website first.
          </p>
          {hasStoredPassword && (
            <label className="mb-4 flex min-h-11 items-center gap-2 text-sm">
              <input type="checkbox" checked={removePassword} onChange={(e) => setRemovePassword(e.target.checked)} />
              Remove the saved password from EduQuest
            </label>
          )}
          <div className="mt-4 flex justify-end gap-3">
            <Button type="button" disabled={isSubmitting} onClick={onClose}>Cancel</Button>
            <Button type="submit" variant="primary" disabled={isSubmitting}>{isSubmitting ? 'Saving...' : 'Save changes'}</Button>
          </div>
        </form>
      )}
    </ModalDialog>
  );
}
