'use client';

import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { Input } from '@/components/ui/input';
import { listEmployees, type EmployeeListItemDto } from '@/features/core/employees/api/employees.client';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { createApplicationUser, type ApplicationUserCreatedDto } from '../api/users.client';
import { createUserFormSchema } from '../schemas/user-form.schema';

export interface CreateUserModalProps {
  readonly open: boolean;
  readonly onClose: () => void;
  readonly onCreated: (created: ApplicationUserCreatedDto) => Promise<void> | void;
}

export function CreateUserModal({ open, onClose, onCreated }: CreateUserModalProps) {
  const [businessId, setBusinessId] = useState('');
  const [email, setEmail] = useState('');
  const [displayName, setDisplayName] = useState('');
  const [linkedEmployeeId, setLinkedEmployeeId] = useState('');
  const [credentialVaultUri, setCredentialVaultUri] = useState('');
  const [employees, setEmployees] = useState<ReadonlyArray<EmployeeListItemDto>>([]);
  const [loadingEmployees, setLoadingEmployees] = useState(false);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (!open) return;
    let cancelled = false;
    setLoadingEmployees(true);
    listEmployees()
      .then((page) => {
        if (!cancelled) setEmployees(page.items);
      })
      .catch(() => {
        if (!cancelled) setEmployees([]);
      })
      .finally(() => {
        if (!cancelled) setLoadingEmployees(false);
      });
    return () => {
      cancelled = true;
    };
  }, [open]);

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
    if (isSubmitting) return;

    const parsed = createUserFormSchema.safeParse({
      businessId,
      email,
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
      const created = await createApplicationUser({
        businessId: parsed.data.businessId,
        email: parsed.data.email,
        displayName: parsed.data.displayName,
        linkedEmployeeId: parsed.data.linkedEmployeeId || null,
        credentialVaultUri: parsed.data.credentialVaultUri || null
      });
      await onCreated(created);
      onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to create application user.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={open}
      title="Create Application User"
      description="Register a Google Workspace login account. First-time OIDC binding occurs on initial sign-in."
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <AccessibleField id="usr-create-bid" label="User Business ID" hint="Format: USR-1001" error={fieldErrors.businessId} required>
          {(aria) => <Input {...aria} isCodeOrIdentifier value={businessId} onChange={(e) => setBusinessId(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="usr-create-email" label="Workspace Email" error={fieldErrors.email} required>
          {(aria) => <Input {...aria} type="email" value={email} onChange={(e) => setEmail(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="usr-create-name" label="Display Name" error={fieldErrors.displayName} required>
          {(aria) => <Input {...aria} value={displayName} onChange={(e) => setDisplayName(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="usr-create-emp" label="Linked Employee (Optional)">
          {(aria) => (
            <EntityCombobox
              id={aria.id}
              name="linkedEmployeeId"
              value={linkedEmployeeId}
              onChange={setLinkedEmployeeId}
              options={employeeOptions}
              loading={loadingEmployees}
              placeholder="Search employee by ID, name, or email..."
              aria-describedby={aria['aria-describedby']}
            />
          )}
        </AccessibleField>
        <AccessibleField id="usr-create-vault" label="Credential Vault URI (Optional)" hint="Example: vault://eduquest/users/usr-1001" error={fieldErrors.credentialVaultUri}>
          {(aria) => <Input {...aria} isCodeOrIdentifier value={credentialVaultUri} onChange={(e) => setCredentialVaultUri(e.target.value)} />}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
          <Button type="button" disabled={isSubmitting} onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>
            {isSubmitting ? 'Creating...' : 'Create User'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
