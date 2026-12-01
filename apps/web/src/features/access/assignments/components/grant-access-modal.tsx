'use client';

import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import {
  grantEmployeeAccess,
  type ServiceEmployeeAccessItemDto
} from '../api/assignments.client';
import { useGrantAccessLookups } from '../hooks/use-grant-access-lookups';
import { grantAccessSchema } from '../schemas/access-assignment.schema';

export interface GrantedAssignmentPayload {
  readonly assignmentId: string;
  readonly serviceId: string;
  readonly serviceAccountId: string;
  readonly employeeId: string;
  readonly accessRole: string;
  readonly status: string;
  readonly rowVersion: number;
  /** Optional human metadata populated from the selected lookup DTOs for immediate UI rendering */
  readonly accountIdentifier?: string;
  readonly isSharedAccount?: boolean;
  readonly employeeBusinessId?: string;
  readonly employeeFullName?: string;
}

export interface GrantAccessModalProps {
  readonly open: boolean;
  readonly onClose: () => void;
  readonly onGranted: (assignment: GrantedAssignmentPayload) => void;
  /** Optional: locks the service account selector to a single application context */
  readonly scopedServiceId?: string;
  /** Optional: existing assignments used to mark employees who already hold an active seat */
  readonly existingAssignments?: ReadonlyArray<ServiceEmployeeAccessItemDto>;
}

interface GrantFieldErrors {
  readonly serviceAccountId?: string;
  readonly employeeId?: string;
  readonly accessRole?: string;
}

export function GrantAccessModal({
  open,
  onClose,
  onGranted,
  scopedServiceId,
  existingAssignments = []
}: GrantAccessModalProps) {
  const [selectedServiceFilter, setSelectedServiceFilter] = useState(scopedServiceId ?? '');
  const [serviceAccountId, setServiceAccountId] = useState('');
  const [employeeId, setEmployeeId] = useState('');
  const [accessRole, setAccessRole] = useState('Member');
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [fieldErrors, setFieldErrors] = useState<GrantFieldErrors>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const {
    serviceAccounts,
    employees,
    services,
    isLoading,
    isEmployeeListTruncated,
    loadError,
    reload
  } = useGrantAccessLookups(open, scopedServiceId);

  // Reset modal form state cleanly each time it opens
  useEffect(() => {
    if (!open) return;
    setSelectedServiceFilter(scopedServiceId ?? '');
    setServiceAccountId('');
    setEmployeeId('');
    setAccessRole('Member');
    setFieldErrors({});
    setApiError(null);
    setIsSubmitting(false);
  }, [open, scopedServiceId]);

  const serviceFilterOptions = useMemo(
    () => [
      { value: '', label: `All Applications (${services.length})` },
      ...services.map((svc) => ({
        value: svc.serviceId,
        label: `${svc.serviceName} (${svc.serviceBusinessId})`
      }))
    ],
    [services]
  );

  const serviceAccountOptions = useMemo<ReadonlyArray<EntityComboboxOption>>(() => {
    const visibleAccounts = selectedServiceFilter
      ? serviceAccounts.filter((sa) => sa.serviceId === selectedServiceFilter)
      : serviceAccounts;

    return visibleAccounts.map((sa) => {
      const isExternalActive = sa.externalStatus.toLowerCase() === 'active';
      const accountMode = sa.isSharedAccount ? 'Shared' : 'Individual';
      const primaryLabel =
        sa.displayLabel && sa.displayLabel !== sa.accountIdentifier
          ? `${sa.displayLabel} — ${sa.accountIdentifier}`
          : sa.accountIdentifier;

      return {
        value: sa.id,
        label: primaryLabel,
        code: sa.serviceBusinessId,
        subtitle: `${sa.serviceName} · ${accountMode} · Verification: ${sa.verificationStatus}`,
        badge: accountMode,
        searchKeywords: `${sa.serviceName} ${sa.serviceBusinessId} ${sa.accountIdentifier} ${sa.displayLabel} ${accountMode} ${sa.verificationStatus}`,
        disabled: !isExternalActive,
        disabledReason: !isExternalActive ? `Account ${sa.externalStatus}` : undefined
      };
    });
  }, [serviceAccounts, selectedServiceFilter]);

  const activeAssignedEmployeeIdsForAccount = useMemo(() => {
    if (!serviceAccountId) return new Set<string>();
    return new Set(
      existingAssignments
        .filter((a) => a.serviceAccountId === serviceAccountId && a.status !== 'Removed')
        .map((a) => a.employeeId)
    );
  }, [existingAssignments, serviceAccountId]);

  const employeeOptions = useMemo<ReadonlyArray<EntityComboboxOption>>(() => {
    // Sort active employees first, then alphabetically by derived full name
    const sorted = [...employees].sort((a, b) => {
      const aActive = a.status.toLowerCase() === 'active' ? 0 : 1;
      const bActive = b.status.toLowerCase() === 'active' ? 0 : 1;
      if (aActive !== bActive) return aActive - bActive;
      return a.derivedFullName.localeCompare(b.derivedFullName);
    });

    return sorted.map((emp) => {
      const isActive = emp.status.toLowerCase() === 'active';
      const isAlreadyAssigned = activeAssignedEmployeeIdsForAccount.has(emp.id);

      let disabledReason: string | undefined;
      if (!isActive) {
        disabledReason = `Status: ${emp.status}`;
      } else if (isAlreadyAssigned) {
        disabledReason = 'Already assigned';
      }

      return {
        value: emp.id,
        label: emp.derivedFullName,
        code: emp.businessId,
        subtitle: `${emp.workEmail} · ${emp.departmentName} · ${emp.jobTitle}`,
        badge: isActive ? emp.departmentName : emp.status,
        searchKeywords: `${emp.businessId} ${emp.derivedFullName} ${emp.workEmail} ${emp.departmentName} ${emp.jobTitle}`,
        disabled: !isActive || isAlreadyAssigned,
        disabledReason
      };
    });
  }, [employees, activeAssignedEmployeeIdsForAccount]);

  const selectedServiceAccount = useMemo(
    () => serviceAccounts.find((sa) => sa.id === serviceAccountId) ?? null,
    [serviceAccounts, serviceAccountId]
  );

  const selectedEmployee = useMemo(
    () => employees.find((emp) => emp.id === employeeId) ?? null,
    [employees, employeeId]
  );

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;

    setFieldErrors({});
    setApiError(null);

    const parsed = grantAccessSchema.safeParse({ serviceAccountId, employeeId, accessRole });
    if (!parsed.success) {
      const nextErrors: Record<string, string> = {};
      for (const issue of parsed.error.issues) {
        const key = String(issue.path[0] ?? '');
        if (key && !nextErrors[key]) {
          nextErrors[key] = issue.message;
        }
      }
      setFieldErrors(nextErrors);
      return;
    }

    setIsSubmitting(true);
    try {
      const res = await grantEmployeeAccess(parsed.data);
      onGranted({
        assignmentId: res.assignmentId,
        serviceId: res.serviceId,
        serviceAccountId: res.serviceAccountId,
        employeeId: res.employeeId,
        accessRole: res.accessRole,
        status: res.status,
        rowVersion: Number(res.rowVersion ?? 1),
        accountIdentifier: selectedServiceAccount?.accountIdentifier,
        isSharedAccount: selectedServiceAccount?.isSharedAccount,
        employeeBusinessId: selectedEmployee?.businessId,
        employeeFullName: selectedEmployee?.derivedFullName
      });
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) {
        setApiError(err.translated);
      } else {
        setApiError({
          errorCode: 'GRANT_REQUEST_FAILED',
          summary: 'Could not grant the employee seat.',
          actionableGuidance: 'Please retry or check application logs.',
          correlationId: 'client-local'
        } as TranslatedUiError);
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={open}
      title="Grant Employee Service Seat"
      description="Binds an active employee to a verified service account."
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={apiError ?? loadError} />
      {loadError ? (
        <div style={{ marginBlockEnd: '0.75rem' }}>
          <Button type="button" onClick={reload}>
            Retry Lookup
          </Button>
        </div>
      ) : null}

      <form onSubmit={handleSubmit} noValidate>
        {!scopedServiceId && services.length > 1 ? (
          <AccessibleField
            id="grant-service-filter"
            label="Filter by Application"
            hint="Optional — narrow service accounts by application."
          >
            {(p) => (
              <Select
                {...p}
                name="serviceFilter"
                value={selectedServiceFilter}
                options={serviceFilterOptions}
                disabled={isLoading}
                onChange={(e) => {
                  const nextSvcId = e.target.value;
                  setSelectedServiceFilter(nextSvcId);
                  if (
                    nextSvcId &&
                    selectedServiceAccount &&
                    selectedServiceAccount.serviceId !== nextSvcId
                  ) {
                    setServiceAccountId('');
                  }
                }}
              />
            )}
          </AccessibleField>
        ) : null}

        <AccessibleField
          id="grant-sa-id"
          label="Service Account"
          hint="Search by application name, account email/identifier, or shared status."
          error={fieldErrors.serviceAccountId}
          required
        >
          {(p) => (
            <EntityCombobox
              {...p}
              name="serviceAccountId"
              value={serviceAccountId}
              options={serviceAccountOptions}
              loading={isLoading}
              loadingLabel="Loading service accounts..."
              emptyLabel="No matching service accounts found."
              placeholder="Search service account (e.g., Canva, design@...)..."
              onChange={(nextId) => {
                setServiceAccountId(nextId);
                setFieldErrors((prev) => ({ ...prev, serviceAccountId: undefined }));
                // Clear employee selection if they already hold an active seat on the newly chosen account
                if (
                  nextId &&
                  employeeId &&
                  existingAssignments.some(
                    (a) =>
                      a.serviceAccountId === nextId &&
                      a.employeeId === employeeId &&
                      a.status !== 'Removed'
                  )
                ) {
                  setEmployeeId('');
                }
              }}
            />
          )}
        </AccessibleField>

        <AccessibleField
          id="grant-emp-id"
          label="Employee"
          hint={
            isEmployeeListTruncated
              ? 'Showing the first loaded batch of employees. Search by name, EMP ID, email, or department.'
              : 'Search by employee name, business ID (e.g., EMP-101), email, or department.'
          }
          error={fieldErrors.employeeId}
          required
        >
          {(p) => (
            <EntityCombobox
              {...p}
              name="employeeId"
              value={employeeId}
              options={employeeOptions}
              loading={isLoading}
              loadingLabel="Loading employees..."
              emptyLabel="No matching active employees found."
              placeholder="Search employee (e.g., Carlo Mendoza, EMP-101)..."
              onChange={(nextId) => {
                setEmployeeId(nextId);
                setFieldErrors((prev) => ({ ...prev, employeeId: undefined }));
              }}
            />
          )}
        </AccessibleField>

        <AccessibleField
          id="grant-role"
          label="Seat Role"
          error={fieldErrors.accessRole}
          required
        >
          {(p) => (
            <Input
              {...p}
              name="accessRole"
              value={accessRole}
              onChange={(e) => {
                setAccessRole(e.target.value);
                setFieldErrors((prev) => ({ ...prev, accessRole: undefined }));
              }}
              required
            />
          )}
        </AccessibleField>

        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose} disabled={isSubmitting}>
            Cancel
          </Button>
          <Button type="submit" variant="primary" disabled={isSubmitting || isLoading}>
            {isSubmitting ? 'Granting...' : 'Grant Seat'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}