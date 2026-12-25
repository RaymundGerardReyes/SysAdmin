'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import type { ApiSchema } from '@/types/openapi.generated';
import { updateDepartment, type DepartmentDto } from '../api/departments.client';

const STATUS_TO_CODE: Record<string, '1' | '2' | '3'> = {
  Active: '1',
  Inactive: '2',
  Archived: '3'
};

const CODE_TO_STATUS: Record<'1' | '2' | '3', string> = {
  '1': 'Active',
  '2': 'Inactive',
  '3': 'Archived'
};

export interface EditDepartmentModalProps {
  readonly open: boolean;
  readonly department: DepartmentDto;
  readonly onClose: () => void;
  readonly onUpdated: (patch: { name: string; description: string | null; status: string; rowVersion: number }) => void;
}

export function EditDepartmentModal({
  open,
  department,
  onClose,
  onUpdated
}: EditDepartmentModalProps) {
  const [name, setName] = useState(department.name);
  const [description, setDescription] = useState(department.description ?? '');
  const [statusCode, setStatusCode] = useState<'1' | '2' | '3'>(STATUS_TO_CODE[department.status] ?? '1');
  const [parentDepartmentId, setParentDepartmentId] = useState(department.parentDepartmentId ?? '');
  const [nameError, setNameError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const rowVersion = Number(department.rowVersion ?? 1);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;

    const cleanName = name.trim();
    if (cleanName.length < 2) {
      setNameError('Department name must be at least 2 characters.');
      return;
    }

    setNameError(null);
    setApiError(null);
    setIsSubmitting(true);
    try {
      const updated = await updateDepartment(department.id, {
        name: cleanName,
        description: description.trim() || null,
        status: Number(statusCode) as ApiSchema<'DepartmentStatus'>,
        parentDepartmentId: parentDepartmentId.trim() || null,
        expectedRowVersion: rowVersion
      });
      onUpdated({
        name: updated.name,
        description: description.trim() || null,
        status: updated.status || CODE_TO_STATUS[statusCode],
        rowVersion: Number(updated.rowVersion ?? rowVersion + 1)
      });
      onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to update department.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={open}
      title={`Edit Department — ${department.businessId}`}
      description="Updates department metadata and hierarchy while enforcing cycle detection."
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <OptimisticVersionGuard
          expectedRowVersion={rowVersion}
          hasConflict={Boolean(apiError?.isConcurrencyConflict)}
        />
        <AccessibleField id="dept-edit-name" label="Department Name" error={nameError} required>
          {(aria) => <Input {...aria} value={name} onChange={(e) => setName(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="dept-edit-desc" label="Description">
          {(aria) => <Input {...aria} value={description} onChange={(e) => setDescription(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="dept-edit-status" label="Department Status" required>
          {(aria) => (
            <Select
              {...aria}
              value={statusCode}
              onChange={(e) => setStatusCode(e.target.value as '1' | '2' | '3')}
              options={[
                { value: '1', label: 'Active (1)' },
                { value: '2', label: 'Inactive (2)' },
                { value: '3', label: 'Archived (3)' }
              ]}
            />
          )}
        </AccessibleField>
        <AccessibleField id="dept-edit-parent" label="Parent Department UUID (Optional)">
          {(aria) => (
            <Input
              {...aria}
              isCodeOrIdentifier
              value={parentDepartmentId}
              onChange={(e) => setParentDepartmentId(e.target.value)}
            />
          )}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
          <Button type="button" disabled={isSubmitting} onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>
            {isSubmitting ? 'Saving...' : 'Save Department'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
