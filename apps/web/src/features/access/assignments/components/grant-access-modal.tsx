'use client';

import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { EntityCombobox } from '@/components/ui/entity-combobox';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import type { ServiceAccountDto } from '@/features/access/accounts/api/service-accounts.client';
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
  readonly credentialReleaseId?: string;
  readonly credentialReleasePortalPath?: string;
}

export interface GrantAccessModalProps {
  readonly open: boolean;
  readonly onClose: () => void;
  readonly onGranted: (assignment: GrantedAssignmentPayload) => void;
  readonly scopedServiceId?: string;
  readonly existingAssignments?: ReadonlyArray<ServiceEmployeeAccessItemDto>;
  readonly initialServiceAccounts?: ReadonlyArray<ServiceAccountDto>;
}

export function GrantAccessModal({
  open,
  onClose,
  onGranted,
  scopedServiceId,
  existingAssignments = [],
  initialServiceAccounts = []
}: GrantAccessModalProps) {
  const form = useGrantAccessForm({
    open,
    scopedServiceId,
    existingAssignments,
    initialServiceAccounts,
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
              ? 'Showing the first loaded batch of employees. Type @ or search by name, EMP ID, email, or department (queries backend automatically).'
              : 'Type @ or search by employee name, business ID (e.g., @EMP-101), email, or department.'
          }
          error={form.fieldErrors.employeeId}
          required
        >
          {(p) => (
            <EntityCombobox
              {...p}
              name="employeeId"
              mentionTrigger="@"
              onQueryChange={form.setEmployeeSearchQuery}
              value={form.employeeId}
              options={form.employeeOptions}
              loading={form.isLoading || form.isSearchingEmployees}
              loadingLabel="Loading employees..."
              emptyLabel="No matching active employees found."
              placeholder="Type @ or search employee (e.g., @Carlo Mendoza, @EMP-101)..."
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

        <div
          style={{
            marginBlockEnd: '1rem',
            padding: '0.75rem',
            borderRadius: '0.375rem',
            border: '1px solid var(--border-subtle, #cbd5e1)'
          }}
        >
          <label style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', fontWeight: 600, fontSize: '0.875rem' }}>
            <input
              type="checkbox"
              name="sendCredentialViaChat"
              checked={form.canIssueCredentialRelease && form.sendCredentialViaChat}
              disabled={!form.canIssueCredentialRelease || form.isSubmitting}
              onChange={(e) => form.setSendCredentialViaChat(e.target.checked)}
            />
            Send credential access notification via Google Chat
          </label>
          <p style={{ margin: '0.25rem 0 0', fontSize: '0.75rem', color: 'var(--text-muted)' }}>
            {form.canIssueCredentialRelease
              ? 'Issues a short-lived one-time protected portal link (passwords are never sent in Google Chat).'
              : 'Select a vault-backed service account to enable protected credential distribution (SSO-Federated accounts have no stored secret).'}
          </p>
          {form.canIssueCredentialRelease && form.sendCredentialViaChat ? (
            <div style={{ marginBlockStart: '0.5rem' }}>
              <AccessibleField
                id="grant-release-ttl"
                label="Release Expiration (Minutes)"
                hint="1 to 1440 minutes (default 15)."
              >
                {(p) => (
                  <Input
                    {...p}
                    type="number"
                    min={1}
                    max={1440}
                    name="releaseTtlMinutes"
                    value={form.releaseTtlMinutes}
                    onChange={(e) => form.setReleaseTtlMinutes(e.target.value)}
                  />
                )}
              </AccessibleField>
            </div>
          ) : null}
        </div>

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
