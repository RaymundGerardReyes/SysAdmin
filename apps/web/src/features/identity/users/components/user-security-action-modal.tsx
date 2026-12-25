'use client';

import type { FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import type { ApplicationUserSummaryDto } from '../api/users.client';

export type UserSecurityActionMode = 'revoke' | 'suspend' | 'disable' | 'reactivate';

export interface UserSecurityActionModalProps {
  readonly user: ApplicationUserSummaryDto | null;
  readonly actionMode: UserSecurityActionMode;
  readonly auditReason: string;
  readonly reasonError: string | null;
  readonly isSubmitting: boolean;
  readonly onAuditReasonChange: (value: string) => void;
  readonly onClose: () => void;
  readonly onConfirm: (e: FormEvent) => void;
}

export function UserSecurityActionModal({
  user,
  actionMode,
  auditReason,
  reasonError,
  isSubmitting,
  onAuditReasonChange,
  onClose,
  onConfirm
}: UserSecurityActionModalProps) {
  const title =
    actionMode === 'disable'
      ? 'Emergency Disable User'
      : actionMode === 'suspend'
        ? 'Suspend Application User'
        : actionMode === 'reactivate'
          ? 'Reactivate Application User'
          : 'Revoke Active Sessions';

  return (
    <ModalDialog
      open={user !== null}
      title={title}
      description={user ? `Target account: ${user.email}` : undefined}
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <form onSubmit={onConfirm}>
        <AccessibleField id="identity-audit-reason" label="Audit Reason" error={reasonError} required>
          {(ariaProps) => (
            <Input
              {...ariaProps}
              name="auditReason"
              value={auditReason}
              onChange={(e) => onAuditReasonChange(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" autoFocus disabled={isSubmitting} onClick={onClose}>
            Cancel
          </Button>
          <Button
            type="submit"
            variant={actionMode === 'disable' || actionMode === 'suspend' ? 'danger' : 'primary'}
            disabled={isSubmitting}
          >
            {isSubmitting ? 'Applying...' : 'Confirm Audited Action'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
