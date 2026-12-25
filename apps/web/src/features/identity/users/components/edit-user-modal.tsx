'use client';

import { useCallback, useEffect, useMemo, useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { Input } from '@/components/ui/input';
import { listEmployees, type EmployeeListItemDto } from '@/features/core/employees/api/employees.client';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  getApplicationUserById,
  updateApplicationUser,
  type ApplicationUserSummaryDto,
  type ApplicationUserUpdatedDto
} from '../api/users.client';
import { updateUserFormSchema } from '../schemas/user-form.schema';

export interface EditUserModalProps {
  readonly user: ApplicationUserSummaryDto | null;
  readonly onClose: () => void;
  readonly onUpdated: (updated: ApplicationUserUpdatedDto) => Promise<void> | void;
}

export function EditUserModal({ user, onClose, onUpdated }: EditUserModalProps) {
  const [displayName, setDisplayName] = useState('');
  const [linkedEmployeeId, setLinkedEmployeeId] = useState('');
  const [credentialVaultUri, setCredentialVaultUri] = useState('');
  const [rowVersion, setRowVersion] = useState(1);
  const [employees, setEmployees] = useState<ReadonlyArray<EmployeeListItemDto>>([]);
  const [loading, setLoading] = useState(false);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const loadDetail = useCallback(async (target: ApplicationUserSummaryDto) => {
    setLoading(true);
    setApiError(null);
    try {
      const [detail, empPage] = await Promise.all([
        getApplicationUserById(target.id),
        listEmployees().catch(() => ({ items: [] as EmployeeListItemDto[] }))
      ]);
      setDisplayName(detail.displayName);
      setLinkedEmployeeId(detail.linkedEmployeeId ?? '');
      setCredentialVaultUri(detail.credentialVaultRef ?? '');
      setRowVersion(Number(detail.rowVersion ?? target.rowVersion ?? 1));
      setEmployees(empPage.items);
    } catch (err) {
      setDisplayName(target.displayName);
      setLinkedEmployeeId(target.linkedEmployeeId ?? '');
      setRowVersion(Number(target.rowVersion ?? 1));
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to load user details.' }, 500)
      );
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    if (user) void loadDetail(user);
  }, [user, loadDetail]);

  const employeeOptions = useMemo<ReadonlyArray<EntityComboboxOption>>(
    () =>
      employees.map((emp) => ({
        value: emp.id,
        label: emp.derivedFullName,
        code: emp.businessId,
        subtitle: `${emp.workEmail} · ${emp.departmentName}`,
        badge: emp.status
      })),
    [employees]
  );

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!user || isSubmitting) return;

    const parsed = updateUserFormSchema.safeParse({
      displayName,
      linkedEmployeeId,
      credentialVaultUri
    });
    if (!parsed.success) {
      const next: Record<string, string> = {};
      for (const issue of parsed.error.issues) {
        const key = String(issue.path[0] ?? '_form');
        if (!next[key]) next[key] = issue.message;
      }
      setFieldErrors(next);
      return;
    }

    setFieldErrors({});
    setApiError(null);
    setIsSubmitting(true);
    try {
      const updated = await updateApplicationUser(user.id, {
        displayName: parsed.data.displayName,
        linkedEmployeeId: parsed.data.linkedEmployeeId || null,
        credentialVaultUri: parsed.data.credentialVaultUri || null,
        expectedRowVersion: rowVersion
      });
      await onUpdated(updated);
      onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to update application user.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={user !== null}
      title={user ? `Edit User — ${user.businessId}` : 'Edit Application User'}
      description={user ? `Workspace Email: ${user.email}` : undefined}
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      {loading ? (
        <p>Loading latest user details...</p>
      ) : (
        <form onSubmit={handleSubmit}>
          <OptimisticVersionGuard
            expectedRowVersion={rowVersion}
            hasConflict={apiError?.status === 409}
            onReloadLatest={() => {
              if (user) void loadDetail(user);
            }}
          />
          <AccessibleField id="usr-edit-name" label="Display Name" error={fieldErrors.displayName} required>
            {(aria) => <Input {...aria} value={displayName} onChange={(e) => setDisplayName(e.target.value)} />}
          </AccessibleField>
          <AccessibleField id="usr-edit-emp" label="Linked Employee (Optional)">
            {(aria) => (
              <EntityCombobox
                id={aria.id}
                name="linkedEmployeeId"
                value={linkedEmployeeId}
                onChange={setLinkedEmployeeId}
                options={employeeOptions}
                placeholder="Search employee by ID, name, or email..."
                aria-describedby={aria['aria-describedby']}
              />
            )}
          </AccessibleField>
          <AccessibleField id="usr-edit-vault" label="Credential Vault URI (Optional)" hint="vault://, dotenvx://, or env://" error={fieldErrors.credentialVaultUri}>
            {(aria) => <Input {...aria} isCodeOrIdentifier value={credentialVaultUri} onChange={(e) => setCredentialVaultUri(e.target.value)} />}
          </AccessibleField>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
            <Button type="button" disabled={isSubmitting} onClick={onClose}>Cancel</Button>
            <Button type="submit" variant="primary" disabled={isSubmitting}>
              {isSubmitting ? 'Saving...' : 'Save User'}
            </Button>
          </div>
        </form>
      )}
    </ModalDialog>
  );
}
