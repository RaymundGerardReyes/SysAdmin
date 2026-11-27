'use client';

import { useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { assignDepartmentHead, type DepartmentDto } from '../api/departments.client';

export interface AssignHeadModalProps {
  readonly department: DepartmentDto | null;
  readonly onClose: () => void;
  readonly onAssigned: (departmentId: string, headEmployeeId: string, newVersion: number) => void;
}

export function AssignHeadModal({ department, onClose, onAssigned }: AssignHeadModalProps) {
  const [headEmployeeId, setHeadEmployeeId] = useState('');
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const rowVersion = Number(department?.rowVersion ?? 1);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!department || !headEmployeeId.trim()) return;
    setApiError(null);
    try {
      const res = await assignDepartmentHead(department.id, headEmployeeId.trim(), rowVersion);
      onAssigned(department.id, res.headEmployeeId, Number(res.rowVersion ?? rowVersion + 1));
      setHeadEmployeeId('');
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <ModalDialog
      open={department !== null}
      title="Assign Department Head"
      description={department ? `Department: ${department.name} (${department.businessId})` : undefined}
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <OptimisticVersionGuard
          expectedRowVersion={rowVersion}
          hasConflict={Boolean(apiError?.isConcurrencyConflict)}
          onReloadLatest={onClose}
        />
        <AccessibleField
          id="assign-head-emp-id"
          label="Active Employee UUID"
          hint="Must belong to an active employee record."
          required
        >
          {(ariaProps) => (
            <Input
              {...ariaProps}
              name="headEmployeeId"
              disableAutocorrect
              value={headEmployeeId}
              onChange={(e) => setHeadEmployeeId(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant="primary">
            Assign Head
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
