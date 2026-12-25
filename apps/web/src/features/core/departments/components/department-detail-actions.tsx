'use client';

import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { listEmployees, type EmployeeListItemDto } from '@/features/core/employees/api/employees.client';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  assignDepartmentHead,
  clearDepartmentHead,
  type DepartmentDto
} from '../api/departments.client';
import { EditDepartmentModal } from './edit-department-modal';

export interface DepartmentDetailActionsProps {
  readonly embedded?: boolean;
  readonly initialDepartment: DepartmentDto;
}

export function DepartmentDetailActions({ initialDepartment, embedded = false }: DepartmentDetailActionsProps) {
  const [dept, setDept] = useState<DepartmentDto>(initialDepartment);
  const [editOpen, setEditOpen] = useState(false);
  const [assignOpen, setAssignOpen] = useState(false);
  const [selectedHeadId, setSelectedHeadId] = useState(initialDepartment.headEmployeeId ?? '');
  const [employees, setEmployees] = useState<ReadonlyArray<EmployeeListItemDto>>([]);
  const [loadingEmployees, setLoadingEmployees] = useState(false);
  const [busy, setBusy] = useState(false);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);

  useEffect(() => {
    if (!assignOpen) return;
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
  }, [assignOpen]);

  const employeeOptions = useMemo<ReadonlyArray<EntityComboboxOption>>(
    () =>
      employees.map((e) => ({
        value: e.id,
        label: e.derivedFullName,
        code: e.businessId,
        subtitle: `${e.workEmail} · ${e.departmentName}`,
        badge: e.status
      })),
    [employees]
  );

  const rowVersion = Number(dept.rowVersion ?? 1);

  const handleAssignHead = async (e: FormEvent) => {
    e.preventDefault();
    if (!selectedHeadId.trim() || busy) return;
    setApiError(null);
    setBusy(true);
    try {
      const res = await assignDepartmentHead(dept.id, selectedHeadId.trim(), rowVersion);
      const match = employees.find((emp) => emp.id === res.headEmployeeId);
      setDept((prev) => ({
        ...prev,
        headEmployeeId: res.headEmployeeId,
        headEmployeeName: match?.derivedFullName ?? prev.headEmployeeName ?? res.headEmployeeId,
        rowVersion: Number(res.rowVersion ?? rowVersion + 1)
      }));
      setStatusMessage(`Assigned department head (${match?.derivedFullName ?? res.headEmployeeId}).`);
      setAssignOpen(false);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to assign department head.' }, 500)
      );
    } finally {
      setBusy(false);
    }
  };

  const handleClearHead = async () => {
    if (busy || !dept.headEmployeeId) return;
    setApiError(null);
    setBusy(true);
    try {
      const res = await clearDepartmentHead(dept.id, rowVersion);
      setDept((prev) => ({
        ...prev,
        headEmployeeId: null,
        headEmployeeName: null,
        rowVersion: Number(res.rowVersion ?? rowVersion + 1)
      }));
      setSelectedHeadId('');
      setStatusMessage('Cleared department head assignment.');
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to clear department head.' }, 500)
      );
    } finally {
      setBusy(false);
    }
  };

  const Heading = embedded ? 'h2' : 'h1';

  return (
    <div>
      <Heading id={embedded ? undefined : 'main-heading'} tabIndex={-1}>
        {dept.name} ({dept.businessId})
      </Heading>
      <UnderstandableErrorSummary error={apiError} />
      {statusMessage ? <AlertBanner tone="success" title={statusMessage} /> : null}

      <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', marginBlockEnd: '1rem' }}>
        <Button type="button" variant="primary" onClick={() => setEditOpen(true)}>
          Edit Department
        </Button>
        <Button type="button" onClick={() => setAssignOpen(true)}>
          Assign Head
        </Button>
        {dept.headEmployeeId ? (
          <Button type="button" variant="danger" disabled={busy} onClick={handleClearHead}>
            Clear Head
          </Button>
        ) : null}
      </div>

      <dl
        style={{
          display: 'grid',
          gridTemplateColumns: 'repeat(auto-fit, minmax(14rem, 1fr))',
          gap: '1rem',
          background: 'var(--surface-card)',
          border: '1px solid var(--border-subtle)',
          borderRadius: '0.75rem',
          padding: '1.25rem'
        }}
      >
        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Status</dt>
          <dd style={{ margin: '0.25rem 0 0' }}>
            <Badge variant={dept.status === 'Active' ? 'success' : 'neutral'}>{dept.status}</Badge>
          </dd>
        </div>
        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Department Head</dt>
          <dd style={{ margin: '0.25rem 0 0', fontWeight: 600 }}>
            {dept.headEmployeeName ?? 'Unassigned'}
          </dd>
        </div>
        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Row Version</dt>
          <dd style={{ margin: '0.25rem 0 0' }}>
            <code>v{String(dept.rowVersion)}</code>
          </dd>
        </div>
      </dl>

      {editOpen ? (
        <EditDepartmentModal
          open={editOpen}
          department={dept}
          onClose={() => setEditOpen(false)}
          onUpdated={(patch) => {
            setDept((prev) => ({ ...prev, ...patch }));
            setStatusMessage(`Updated department ${patch.name} (v${String(patch.rowVersion)}).`);
          }}
        />
      ) : null}

      {assignOpen ? (
        <ModalDialog
          open={assignOpen}
          title={`Assign Department Head — ${dept.businessId}`}
          description="Search an active employee to lead this department."
          onClose={() => {
            if (!busy) setAssignOpen(false);
          }}
        >
          <form onSubmit={handleAssignHead}>
            <OptimisticVersionGuard
              expectedRowVersion={rowVersion}
              hasConflict={Boolean(apiError?.isConcurrencyConflict)}
            />
            <AccessibleField id="dept-head-combobox" label="Department Head Employee" required>
              {(aria) => (
                <EntityCombobox
                  id={aria.id}
                  name="headEmployeeId"
                  value={selectedHeadId}
                  onChange={setSelectedHeadId}
                  options={employeeOptions}
                  loading={loadingEmployees}
                  placeholder="Search employee by ID, name, or email..."
                  aria-describedby={aria['aria-describedby']}
                  required
                />
              )}
            </AccessibleField>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
              <Button type="button" disabled={busy} onClick={() => setAssignOpen(false)}>Cancel</Button>
              <Button type="submit" variant="primary" disabled={busy || !selectedHeadId.trim()}>
                {busy ? 'Assigning...' : 'Confirm Head Assignment'}
              </Button>
            </div>
          </form>
        </ModalDialog>
      ) : null}
    </div>
  );
}
