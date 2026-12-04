'use client';

import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { EntityCombobox } from '@/components/ui/entity-combobox';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import type { ServiceEmployeeAccessItemDto } from '../api/assignments.client';
import { useGrantAccessForm } from '../hooks/use-grant-access-form';

export interface GrantedAssignmentPayload {
  readonly assignmentId: string;
  readonly serviceId: string;
  readonly serviceAccountId: string;
  readonly employeeId: string;
  readonly accessRole: string;
  readonly status: string;
  readonly rowVersion: number;
  readonly accountIdentifier?: string;
  readonly isSharedAccount?: boolean;
  readonly employeeBusinessId?: string;
  readonly employeeFullName?: string;
}

export interface GrantAccessModalProps {
  readonly open: boolean;
  readonly onClose: () => void;
  readonly onGranted: (assignment: GrantedAssignmentPayload) => void;
  readonly scopedServiceId?: string;
  readonly existingAssignments?: ReadonlyArray<ServiceEmployeeAccessItemDto>;
}

export function GrantAccessModal({
  open,
  onClose,
  onGranted,
  scopedServiceId,
  existingAssignments = []
}: GrantAccessModalProps) {
  const form = useGrantAccessForm({
    open,
    scopedServiceId,
    existingAssignments,
    onGranted,
    onClose
  });

  return (
    <ModalDialog
      open={open}
      title="Grant Employee Service Seat"
      description="Binds an active employee to a verified service account."
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={form.apiError ?? form.loadError} />
      {form.loadError ? (
        <div style={{ marginBlockEnd: '0.75rem' }}>
          <Button type="button" onClick={form.reload}>
            Retry Lookup
          </Button>
        </div>
      ) : null}

      <form onSubmit={form.handleSubmit} noValidate>
        {!scopedServiceId && form.services.length > 1 ? (
          <AccessibleField
            id="grant-service-filter"
            label="Filter by Application"
            hint="Optional — narrow service accounts by application."
          >
            {(p) => (
              <Select
                {...p}
                name="serviceFilter"
                value={form.selectedServiceFilter}
                options={form.serviceFilterOptions}
                disabled={form.isLoading}
                onChange={(e) => {
                  const nextSvcId = e.target.value;
                  form.setSelectedServiceFilter(nextSvcId);
                  if (
                    nextSvcId &&
                    form.selectedServiceAccount &&
                    form.selectedServiceAccount.serviceId !== nextSvcId
                  ) {
                    form.setServiceAccountId('');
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
          error={form.fieldErrors.serviceAccountId}
          required
        >
          {(p) => (
            <EntityCombobox
              {...p}
              name="serviceAccountId"
              value={form.serviceAccountId}
              options={form.serviceAccountOptions}
              loading={form.isLoading}
              loadingLabel="Loading service accounts..."
              emptyLabel="No matching service accounts found."
              placeholder="Search service account (e.g., Canva, design@...)..."
              onChange={(nextId) => {
                form.setServiceAccountId(nextId);
                form.setFieldErrors((prev) => ({ ...prev, serviceAccountId: undefined }));
                if (
                  nextId &&
                  form.employeeId &&
                  existingAssignments.some(
                    (a) =>
                      a.serviceAccountId === nextId &&
                      a.employeeId === form.employeeId &&
                      a.status !== 'Removed'
                  )
                ) {
                  form.setEmployeeId('');
                }
              }}
            />
          )}
        </AccessibleField>

        <AccessibleField
          id="grant-emp-id"
          label="Employee"
          hint={
            form.isEmployeeListTruncated
              ? 'Showing the first loaded batch of employees. Search by name, EMP ID, email, or department.'
              : 'Search by employee name, business ID (e.g., EMP-101), email, or department.'
          }
          error={form.fieldErrors.employeeId}
          required
        >
          {(p) => (
            <EntityCombobox
              {...p}
              name="employeeId"
              value={form.employeeId}
              options={form.employeeOptions}
              loading={form.isLoading}
              loadingLabel="Loading employees..."
              emptyLabel="No matching active employees found."
              placeholder="Search employee (e.g., Carlo Mendoza, EMP-101)..."
              onChange={(nextId) => {
                form.setEmployeeId(nextId);
                form.setFieldErrors((prev) => ({ ...prev, employeeId: undefined }));
              }}
            />
          )}
        </AccessibleField>

        <AccessibleField
          id="grant-role"
          label="Seat Role"
          error={form.fieldErrors.accessRole}
          required
        >
          {(p) => (
            <Input
              {...p}
              name="accessRole"
              value={form.accessRole}
              onChange={(e) => {
                form.setAccessRole(e.target.value);
                form.setFieldErrors((prev) => ({ ...prev, accessRole: undefined }));
              }}
              required
            />
          )}
        </AccessibleField>

        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose} disabled={form.isSubmitting}>
            Cancel
          </Button>
          <Button type="submit" variant="primary" disabled={form.isSubmitting || form.isLoading}>
            {form.isSubmitting ? 'Granting...' : 'Grant Seat'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
