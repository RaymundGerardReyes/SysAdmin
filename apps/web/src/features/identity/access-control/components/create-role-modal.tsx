'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { createRole } from '../api/access-control.client';

export interface CreateRoleModalProps {
  readonly open: boolean;
  readonly onClose: () => void;
  readonly onCreated: (code: string) => Promise<void> | void;
}

export function CreateRoleModal({ open, onClose, onCreated }: CreateRoleModalProps) {
  const [code, setCode] = useState('');
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const resetAndClose = () => {
    setCode('');
    setName('');
    setDescription('');
    setFieldError(null);
    setApiError(null);
    onClose();
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;

    const cleanCode = code.trim().toUpperCase();
    const cleanName = name.trim();
    if (!/^[A-Z0-9_]{2,48}$/.test(cleanCode)) {
      setFieldError('Role code must be 2–48 uppercase letters, numbers, or underscores.');
      return;
    }
    if (cleanName.length < 2) {
      setFieldError('Role name must be at least 2 characters.');
      return;
    }

    setFieldError(null);
    setApiError(null);
    setIsSubmitting(true);
    try {
      await createRole({ code: cleanCode, name: cleanName, description: description.trim() });
      await onCreated(cleanCode);
      resetAndClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to create role.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={open}
      title="Create RBAC Role"
      description="Create a new workspace role. Assign permissions after creation."
      onClose={() => {
        if (!isSubmitting) resetAndClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <AccessibleField id="role-code" label="Role Code" hint="Example: FINANCE_ANALYST" error={fieldError} required>
          {(aria) => (
            <Input
              {...aria}
              isCodeOrIdentifier
              value={code}
              onChange={(e) => setCode(e.target.value)}
            />
          )}
        </AccessibleField>
        <AccessibleField id="role-name" label="Display Name" required>
          {(aria) => <Input {...aria} value={name} onChange={(e) => setName(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="role-description" label="Description">
          {(aria) => (
            <Input {...aria} value={description} onChange={(e) => setDescription(e.target.value)} />
          )}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
          <Button type="button" disabled={isSubmitting} onClick={resetAndClose}>
            Cancel
          </Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>
            {isSubmitting ? 'Creating...' : 'Create Role'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
