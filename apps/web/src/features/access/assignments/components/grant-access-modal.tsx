'use client';

import { useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { grantEmployeeAccess } from '../api/assignments.client';
import { grantAccessSchema } from '../schemas/access-assignment.schema';

export interface GrantAccessModalProps {
  readonly open: boolean;
  readonly onClose: () => void;
  readonly onGranted: (assignment: {
    assignmentId: string;
    serviceId: string;
    serviceAccountId: string;
    employeeId: string;
    accessRole: string;
    status: string;
    rowVersion: number;
  }) => void;
}

export function GrantAccessModal({ open, onClose, onGranted }: GrantAccessModalProps) {
  const [serviceAccountId, setServiceAccountId] = useState('');
  const [employeeId, setEmployeeId] = useState('');
  const [accessRole, setAccessRole] = useState('Member');
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setFieldError(null);
    setApiError(null);

    const parsed = grantAccessSchema.safeParse({ serviceAccountId, employeeId, accessRole });
    if (!parsed.success) {
      setFieldError(parsed.error.issues[0]?.message ?? 'Invalid grant input.');
      return;
    }

    try {
      const res = await grantEmployeeAccess(parsed.data);
      onGranted({
        assignmentId: res.assignmentId,
        serviceId: res.serviceId,
        serviceAccountId: res.serviceAccountId,
        employeeId: res.employeeId,
        accessRole: res.accessRole,
        status: res.status,
        rowVersion: Number(res.rowVersion ?? 1)
      });
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <ModalDialog
      open={open}
      title="Grant Employee Service Seat"
      description="Binds an active employee to a verified service account."
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <AccessibleField id="grant-sa-id" label="Service Account UUID" error={fieldError} required>
          {(p) => (
            <Input
              {...p}
              name="serviceAccountId"
              disableAutocorrect
              value={serviceAccountId}
              onChange={(e) => setServiceAccountId(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <AccessibleField id="grant-emp-id" label="Employee UUID" required>
          {(p) => (
            <Input
              {...p}
              name="employeeId"
              disableAutocorrect
              value={employeeId}
              onChange={(e) => setEmployeeId(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <AccessibleField id="grant-role" label="Seat Role" required>
          {(p) => (
            <Input
              {...p}
              name="accessRole"
              value={accessRole}
              onChange={(e) => setAccessRole(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant="primary">
            Grant Seat
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
