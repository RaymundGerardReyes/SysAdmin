'use client';

import { useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { removeEmployeeAccess, type ServiceEmployeeAccessItemDto } from '../api/assignments.client';

export interface RemoveAccessModalProps {
  readonly assignment: ServiceEmployeeAccessItemDto | null;
  readonly onClose: () => void;
  readonly onRemoved: (assignmentId: string) => void;
}

export function RemoveAccessModal({ assignment, onClose, onRemoved }: RemoveAccessModalProps) {
  const [acknowledged, setAcknowledged] = useState(false);
  const [auditReason, setAuditReason] = useState('');
  const [error, setError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!assignment || !acknowledged) return;
    if (auditReason.trim().length < 5) {
      setError('Provide an audit reason of at least 5 characters.');
      return;
    }

    try {
      await removeEmployeeAccess(assignment.assignmentId, {
        auditReason: auditReason.trim(),
        expectedRowVersion: Number(assignment.rowVersion ?? 1)
      });
      onRemoved(assignment.assignmentId);
      setAuditReason('');
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <ModalDialog
      open={assignment !== null}
      title="Remove access"
      description={assignment ? `Employee: ${assignment.employeeFullName} (${assignment.accountIdentifier})` : undefined}
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={apiError} />
      {assignment?.isSharedAccount ? (
        <AlertBanner tone="info" title="Other people still use this login">
          This removes the employee’s access but keeps the shared login active for everyone else. Change its password if this person should no longer know it.
        </AlertBanner>
      ) : null}
      <form onSubmit={handleSubmit}>
        <AccessibleField id="remove-seat-reason" label="Why are you removing access?" error={error} required>
          {(p) => (
            <Input
              {...p}
              name="auditReason"
              value={auditReason}
              onChange={(e) => {
                setAuditReason(e.target.value);
                if (error) setError(null);
              }}
              required
            />
          )}
        </AccessibleField>
        <label className="mb-4 flex items-start gap-2">
          <input type="checkbox" checked={acknowledged} onChange={(e) => setAcknowledged(e.target.checked)} />
          I understand this does not sign them out of the service itself.
        </label>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" autoFocus onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant="danger" disabled={!acknowledged}>
            Remove access
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
