'use client';

import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { listEmployees, type EmployeeListItemDto } from '@/features/core/employees/api/employees.client';
import { assignDepartmentHead, type DepartmentDto } from '../api/departments.client';

const UUID_RE = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

export interface AssignHeadModalProps {
  readonly department: DepartmentDto | null;
  readonly onClose: () => void;
  readonly onAssigned: (
    departmentId: string,
    headEmployeeId: string,
    newVersion: number,
    headEmployeeName: string | null
  ) => void;
}

export function AssignHeadModal({ department, onClose, onAssigned }: AssignHeadModalProps) {
  const [headEmployeeId, setHeadEmployeeId] = useState('');
  const [employees, setEmployees] = useState<ReadonlyArray<EmployeeListItemDto>>([]);
  const [isLoadingEmployees, setIsLoadingEmployees] = useState(false);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [fieldError, setFieldError] = useState<string | undefined>(undefined);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const rowVersion = Number(department?.rowVersion ?? 1);

  useEffect(() => {
    if (!department) return;
    let active = true;
    setHeadEmployeeId(department.headEmployeeId ?? '');
    setFieldError(undefined);
    setApiError(null);
    setIsLoadingEmployees(true);

    listEmployees({ limit: 100 })
      .then((page) => {
        if (!active) return;
        setEmployees(page.items);
      })
      .catch(() => {
        if (!active) return;
        setEmployees([]);
      })
      .finally(() => {
        if (active) setIsLoadingEmployees(false);
      });

    return () => {
      active = false;
    };
  }, [department]);

  const employeeOptions = useMemo<ReadonlyArray<EntityComboboxOption>>(
    () =>
      employees.map((emp) => {
        const eligible = emp.status === 'Active' || emp.status === 'Probationary';
        return {
          value: emp.id,
          label: emp.derivedFullName,
          secondaryText: `${emp.businessId} · ${emp.workEmail}${emp.jobTitle ? ` · ${emp.jobTitle}` : ''}`,
          keywords: [emp.businessId, emp.workEmail, emp.departmentName, emp.jobTitle ?? ''],
          disabled: !eligible,
          disabledReason: eligible ? undefined : emp.status
        };
      }),
    [employees]
  );

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!department || isSubmitting) return;
    const trimmed = headEmployeeId.trim();
    if (!UUID_RE.test(trimmed)) {
      setFieldError('Select an active employee from the list.');
      return;
    }

    setFieldError(undefined);
    setApiError(null);
    setIsSubmitting(true);
    try {
      const res = await assignDepartmentHead(department.id, trimmed, rowVersion);
      const selected = employees.find((emp) => emp.id === res.headEmployeeId);
      onAssigned(
        department.id,
        res.headEmployeeId,
        Number(res.rowVersion ?? rowVersion + 1),
        selected?.derivedFullName ?? null
      );
      setHeadEmployeeId('');
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    } finally {
      setIsSubmitting(false);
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
      <form onSubmit={handleSubmit} noValidate>
        <OptimisticVersionGuard
          expectedRowVersion={rowVersion}
          hasConflict={Boolean(apiError?.isConcurrencyConflict)}
          onReloadLatest={onClose}
        />
        <AccessibleField
          id="assign-head-emp-id"
          label="Department Head (Active Employee)"
          hint="Search by employee name, EMP ID (e.g., @EMP-0001), or email."
          error={fieldError}
          required
        >
          {(ariaProps) => (
            <EntityCombobox
              {...ariaProps}
              name="headEmployeeId"
              mentionTrigger="@"
              value={headEmployeeId}
              options={employeeOptions}
              loading={isLoadingEmployees}
              loadingLabel="Loading active employees..."
              emptyLabel="No matching active employees found."
              placeholder="Search employee by name, EMP ID, or email..."
              onChange={(nextId) => {
                setHeadEmployeeId(nextId);
                setFieldError(undefined);
              }}
            />
          )}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose} disabled={isSubmitting}>
            Cancel
          </Button>
          <Button type="submit" variant="primary" disabled={isSubmitting || isLoadingEmployees}>
            {isSubmitting ? 'Assigning...' : 'Assign Head'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
