'use client';

import { useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AlertBanner } from '@/components/ui/alert-banner';
import { AccessibleField } from '@/components/forms/accessible-field';

export interface RestoreSectionPlacementModalProps {
  readonly open: boolean;
  readonly sectionPath: string | null;
  readonly blockingParentPath: string | null;
  readonly onClose: () => void;
  readonly onConfirmRestore: (sectionPath: string, auditReason: string) => Promise<void>;
}

export function RestoreSectionPlacementModal({
  open,
  sectionPath,
  blockingParentPath,
  onClose,
  onConfirmRestore
}: RestoreSectionPlacementModalProps) {
  const [auditReason, setAuditReason] = useState('');
  const [error, setError] = useState<string | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!sectionPath || blockingParentPath) return;
    if (auditReason.trim().length < 5) {
      setError('Provide an audit reason of at least 5 characters.');
      return;
    }
    await onConfirmRestore(sectionPath, auditReason.trim());
    setAuditReason('');
    onClose();
  };

  return (
    <ModalDialog
      open={open}
      title="Restore Hidden Heading Section"
      description={sectionPath ? `Target section path: ${sectionPath}` : undefined}
      onClose={onClose}
    >
      {blockingParentPath ? (
        <AlertBanner tone="warning" title="Parent Section Still Hidden">
          Restore parent section <code>{blockingParentPath}</code> first before restoring child section{' '}
          <code>{sectionPath}</code>.
        </AlertBanner>
      ) : (
        <form onSubmit={handleSubmit}>
          <AccessibleField id="restore-sec-reason" label="Restore Audit Reason" error={error} required>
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
            <Button type="button" onClick={onClose}>
              Cancel
            </Button>
            <Button type="submit" variant="primary">
              Restore Section
            </Button>
          </div>
        </form>
      )}
    </ModalDialog>
  );
}
