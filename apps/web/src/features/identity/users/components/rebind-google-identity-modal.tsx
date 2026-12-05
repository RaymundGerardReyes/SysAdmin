'use client';

import { useState, type FormEvent } from 'react';
import { Dialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { rebindGoogleIdentity, type ApplicationUserSummaryDto } from '../api/users.client';

export interface RebindGoogleIdentityModalProps {
  readonly user: ApplicationUserSummaryDto | null;
  readonly onClose: () => void;
  readonly onRebound: (email: string, revokedSessionsCount: number) => void;
}

export function RebindGoogleIdentityModal({ user, onClose, onRebound }: RebindGoogleIdentityModalProps) {
  const [newGoogleSubject, setNewGoogleSubject] = useState('');
  const [verifiedEmail, setVerifiedEmail] = useState(user?.email ?? '');
  const [auditReason, setAuditReason] = useState('');
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [submitting, setSubmitting] = useState(false);

  if (!user) return null;

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setApiError(null);
    setSubmitting(true);
    try {
      const res = await rebindGoogleIdentity(user.id, {
        newGoogleSubject: newGoogleSubject.trim(),
        verifiedEmail: (verifiedEmail || user.email).trim(),
        auditReason: auditReason.trim()
      });
      onRebound(user.email, Number(res.revokedSessionsCount ?? 0));
      setNewGoogleSubject('');
      setAuditReason('');
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <Dialog
      open
      onClose={onClose}
      title="Administrative Google Identity Rebind"
      description={`Replace the immutable Google subject binding for ${user.email}. All existing sessions will be revoked immediately.`}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <AccessibleField id="rebind-sub" label="New Google Subject (sub)" required>
          {(p) => (
            <Input
              {...p}
              name="newGoogleSubject"
              disableAutocorrect
              value={newGoogleSubject}
              onChange={(e) => setNewGoogleSubject(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <AccessibleField id="rebind-email" label="Verified Workspace Email" required>
          {(p) => (
            <Input
              {...p}
              name="verifiedEmail"
              disableAutocorrect
              value={verifiedEmail || user.email}
              onChange={(e) => setVerifiedEmail(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <AccessibleField id="rebind-reason" label="Mandatory Audit Reason" required>
          {(p) => (
            <Input
              {...p}
              name="auditReason"
              value={auditReason}
              onChange={(e) => setAuditReason(e.target.value)}
              required
            />
          )}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="danger" disabled={submitting}>
            {submitting ? 'Rebinding...' : 'Confirm Google Rebind'}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}
