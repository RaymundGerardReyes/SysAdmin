'use client';

import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { listDepartments } from '@/features/core/departments/api/departments.client';
import { useEffect, useState, type FormEvent } from 'react';
import { Dialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { AlertBanner } from '@/components/ui/alert-banner';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { EMPLOYMENT_STATUS_OPTIONS } from '@/lib/enums';
import { updateEmployeeDepartment, updateEmployeeStatus, type Employee360ProfileDto } from '../api/employees.client';
import { EditEmployeeProfileModal } from './edit-employee-profile-modal';

export interface Employee360LifecycleActionsProps {
  readonly employeeId: string;
  readonly currentStatus: string;
  readonly currentDepartmentId: string;
  readonly initialRowVersion: number;
  readonly profile?: Employee360ProfileDto;
}

export function Employee360LifecycleActions({
  employeeId,
  currentStatus,
  currentDepartmentId,
  initialRowVersion,
  profile
}: Employee360LifecycleActionsProps) {
  const [rowVersion, setRowVersion] = useState(initialRowVersion);
  const [statusModalOpen, setStatusModalOpen] = useState(false);
  const [deptModalOpen, setDeptModalOpen] = useState(false);
  const [editProfileOpen, setEditProfileOpen] = useState(false);
  const [newStatusCode, setNewStatusCode] = useState('');
  const [endDate, setEndDate] = useState('');
  const [auditReason, setAuditReason] = useState('');
  const [newDepartmentId, setNewDepartmentId] = useState('');
  const [options, setOptions] = useState<EntityComboboxOption[]>([]);
  const [loadError, setLoadError] = useState(false);
  useEffect(() => {
    if (!deptModalOpen) return;
    let active = true;
    setNewDepartmentId('');
    setLoadError(false);
    setOptions([]);
    listDepartments().then(({ items }) => {
      if (active) setOptions(items.filter((d) => d.id !== currentDepartmentId && d.status === 'Active')
        .map((d) => ({ label: d.name, code: d.businessId, value: d.id })));
    }).catch(() => { if (active) setLoadError(true); });
    return () => { active = false; };
  }, [currentDepartmentId, deptModalOpen]);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [successMsg, setSuccessMsg] = useState<string | null>(null);

  const handleStatusSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setApiError(null);
    if (!newStatusCode) return;
    try {
      const res = await updateEmployeeStatus(employeeId, {
        newStatus: Number(newStatusCode),
        endDate: endDate.trim() || null,
        auditReason: auditReason.trim(),
        expectedRowVersion: rowVersion
      });
      setRowVersion(Number(res.rowVersion ?? rowVersion + 1));
      setSuccessMsg(`Employment standing updated to ${res.newStatus}; offboarding outbox workflow queued.`);
      setStatusModalOpen(false);
      setAuditReason('');
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  const handleDeptSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setApiError(null);
    if (!options.some((d) => d.value === newDepartmentId) ||
        !/^[a-f\d]{8}-(?:[a-f\d]{4}-){3}[a-f\d]{12}$/i.test(newDepartmentId)) return;
    try {
      const res = await updateEmployeeDepartment(employeeId, {
        newDepartmentId: newDepartmentId.trim(),
        expectedRowVersion: rowVersion
      });
      setRowVersion(Number(res.rowVersion ?? rowVersion + 1));
      setSuccessMsg(`Department transfer persisted (rowVersion v${String(res.rowVersion)}).`);
      setDeptModalOpen(false);
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <section className="eq-panel">
      <UnderstandableErrorSummary error={apiError} />
      {successMsg ? <AlertBanner tone="success" title={successMsg} /> : null}
      <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
        {profile ? (
          <Button type="button" variant="primary" onClick={() => setEditProfileOpen(true)}>
            Edit Profile
          </Button>
        ) : null}
        <Button type="button" onClick={() => setDeptModalOpen(true)}>
          Transfer Department
        </Button>
        {currentStatus !== 'Terminated' && currentStatus !== 'Resigned' ? (
          <Button type="button" variant="danger" onClick={() => {
            setNewStatusCode(''); setEndDate(''); setAuditReason(''); setStatusModalOpen(true);
          }}>
            Trigger Status / Offboarding
          </Button>
        ) : null}
      </div>

      <Dialog open={statusModalOpen} onClose={() => setStatusModalOpen(false)} title="Update Employment Standing / Offboard">
        <form onSubmit={handleStatusSubmit}>
          <OptimisticVersionGuard expectedRowVersion={rowVersion} hasConflict={Boolean(apiError?.isConcurrencyConflict)} />
          <AccessibleField id="emp-new-status" label="New Employment Standing" required>
            {(p) => (
              <Select
                {...p}
                name="newStatus"
                value={newStatusCode}
                onChange={(e) => setNewStatusCode(e.target.value)}
                required
                options={[{ value: '', label: 'Select a standing' }, ...EMPLOYMENT_STATUS_OPTIONS.filter((o) => o.value !== '1')]}
              />
            )}
          </AccessibleField>
          <AccessibleField id="emp-end-dt" label="Effective End Date (YYYY-MM-DD)">
            {(p) => <Input {...p} type="date" name="endDate" value={endDate} onChange={(e) => setEndDate(e.target.value)} />}
          </AccessibleField>
          <AccessibleField id="emp-offboard-reason" label="Mandatory Audit Reason" required>
            {(p) => <Input {...p} name="auditReason" value={auditReason} onChange={(e) => setAuditReason(e.target.value)} required />}
          </AccessibleField>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
            <Button type="button" onClick={() => setStatusModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="danger">Confirm Standing Change</Button>
          </div>
        </form>
      </Dialog>

      <Dialog open={deptModalOpen} onClose={() => setDeptModalOpen(false)} title="Transfer Employee Department">
        <form onSubmit={handleDeptSubmit}>
          <OptimisticVersionGuard expectedRowVersion={rowVersion} hasConflict={Boolean(apiError?.isConcurrencyConflict)} />
          {loadError && <p role="alert">Unable to load departments. Close and reopen to retry.</p>}
          <AccessibleField id="emp-transfer-dept" label="Target active department" required>
            {(p) => <EntityCombobox id={p.id} name="newDepartmentId" options={options}
              value={newDepartmentId} onChange={setNewDepartmentId} required />}
          </AccessibleField>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
            <Button type="button" onClick={() => setDeptModalOpen(false)}>Cancel</Button>
            <Button type="submit" variant="primary" disabled={!newDepartmentId}>Confirm Transfer</Button>
          </div>
        </form>
      </Dialog>
      {profile && editProfileOpen ? (
        <EditEmployeeProfileModal
          open={editProfileOpen}
          profile={profile}
          expectedRowVersion={rowVersion}
          onClose={() => setEditProfileOpen(false)}
          onUpdated={(updated) => {
            setRowVersion(Number(updated.rowVersion ?? rowVersion + 1));
            setSuccessMsg(`Updated profile for ${updated.fullName} (rowVersion v${String(updated.rowVersion)}).`);
          }}
        />
      ) : null}
    </section>
  );
}
