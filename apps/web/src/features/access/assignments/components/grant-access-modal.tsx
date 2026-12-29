'use client';

import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import type { ServiceAccountDto } from '@/features/access/accounts/api/service-accounts.client';
import type { ServiceEmployeeAccessItemDto } from '../api/assignments.client';
import { useGrantAccessForm } from '../hooks/use-grant-access-form';
import { GrantAccountField } from './grant-account-field';
import { GrantCredentialNoticeField } from './grant-credential-notice-field';
import { GrantEmployeePicker } from './grant-employee-picker';
import { GrantResultsPanel } from './grant-results-panel';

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
  readonly scopedServiceLabel?: string;
  readonly existingAssignments?: ReadonlyArray<ServiceEmployeeAccessItemDto>;
  readonly initialServiceAccounts?: ReadonlyArray<ServiceAccountDto>;
}

export function GrantAccessModal({
  open,
  onClose,
  onGranted,
  scopedServiceId,
  scopedServiceLabel,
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
  const { progress } = form;
  const progressLabel = progress
    ? `Giving access ${Math.min(progress.done + 1, progress.total)} of ${progress.total}...`
    : null;
  const employeeCount = form.selectedEmployees.length;

  return (
    <ModalDialog
      open={open}
      preventCancel={form.isSubmitting}
      title="Give people access"
      description={`Choose a login and the employees who may use it${scopedServiceLabel ? ` for ${scopedServiceLabel}` : ''}.`}
      onClose={onClose}
    >
      {form.outcomes ? (
        <GrantResultsPanel
          outcomes={form.outcomes}
          progressLabel={progressLabel}
          onRetryFailed={form.retryFailed}
          onDone={onClose}
        />
      ) : (
        <>
          <UnderstandableErrorSummary error={form.loadError} />
          {form.loadError ? (
            <div className="mb-3">
              <Button onClick={form.reload}>Try again</Button>
            </div>
          ) : null}

          <form onSubmit={form.handleSubmit} noValidate>
            <GrantAccountField form={form} scopedServiceId={scopedServiceId} scopedServiceLabel={scopedServiceLabel} />
            <GrantEmployeePicker form={form} />

            <AccessibleField id="grant-role" label="Role in this service" error={form.fieldErrors.accessRole} required>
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

            <GrantCredentialNoticeField form={form} />

            <p role="status" className="m-0 text-sm text-text-muted">{progressLabel}</p>
            <div className="flex flex-wrap justify-end gap-3">
              <Button onClick={onClose} disabled={form.isSubmitting}>
                Cancel
              </Button>
              <Button type="submit" variant="primary" disabled={form.isSubmitting || form.isLoading}>
                {form.isSubmitting ? 'Saving...' : employeeCount > 1 ? `Give access to ${employeeCount} people` : 'Give access'}
              </Button>
            </div>
          </form>
        </>
      )}
    </ModalDialog>
  );
}
