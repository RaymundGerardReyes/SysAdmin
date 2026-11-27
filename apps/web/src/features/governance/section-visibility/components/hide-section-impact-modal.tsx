'use client';

import { useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import type { NormalizedSectionPlan } from '../schemas/multi-selection-normalizer';

export interface HideSectionImpactModalProps {
  readonly open: boolean;
  readonly plan: NormalizedSectionPlan;
  readonly onClose: () => void;
  readonly onConfirmHide: (auditReason: string) => Promise<void>;
}

export function HideSectionImpactModal({
  open,
  plan,
  onClose,
  onConfirmHide
}: HideSectionImpactModalProps) {
  const [auditReason, setAuditReason] = useState('');
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (auditReason.trim().length < 5) {
      setError('Provide an audit reason of at least 5 characters.');
      return;
    }
    await onConfirmHide(auditReason.trim());
    setAuditReason('');
    onClose();
  };

  return (
    <ModalDialog
      open={open}
      title="Confirm Heading Visibility Hide"
      description="Hiding a heading suppresses its content from non-governance views and ranked search."
      onClose={onClose}
    >
      <form onSubmit={handleSubmit}>
        <p style={{ marginBlockStart: 0 }}>
          Normalized root sections ({plan.normalizedRoots.length}):{' '}
          <code>{plan.normalizedRoots.map((r) => r.sectionPath).join(', ') || 'None'}</code>
        </p>
        {plan.cascadedPaths.length > 0 ? (
          <p style={{ color: 'var(--status-warning)', fontWeight: 600 }}>
            Cascaded child sections ({plan.cascadedPaths.length}): <code>{plan.cascadedPaths.join(', ')}</code>
          </p>
        ) : null}
        <AccessibleField id="hide-sec-reason" label="Audit Reason" error={error} required>
          {(ariaProps) => (
            <Input
              {...ariaProps}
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
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" autoFocus onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant="danger">
            Hide Selected Sections
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
