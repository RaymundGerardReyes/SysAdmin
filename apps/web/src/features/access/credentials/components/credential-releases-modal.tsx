'use client';

import { useCallback, useEffect, useState, type FormEvent } from 'react';
import { ModalDialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import type { ServiceEmployeeAccessItemDto } from '@/features/access/assignments/api/assignments.client';
import {
  issueCredentialRelease,
  listAssignmentCredentialReleases,
  revokeCredentialRelease,
  type CredentialReleaseStatusDto
} from '../api/credential-releases.client';
import { CredentialReleaseStatus } from './credential-release-status';
import { EmployeeChatSpaceLinker } from './employee-chat-space-linker';

function toUiError(err: unknown, errorCode: string, summary: string, actionableGuidance: string): TranslatedUiError {
  return err instanceof ApiClientError
    ? err.translated
    : ({ errorCode, summary, actionableGuidance, correlationId: 'client-local' } as TranslatedUiError);
}

export interface CredentialReleasesModalProps {
  readonly assignment: ServiceEmployeeAccessItemDto | null;
  readonly onClose: () => void;
}

export function CredentialReleasesModal({ assignment, onClose }: CredentialReleasesModalProps) {
  const [releases, setReleases] = useState<ReadonlyArray<CredentialReleaseStatusDto>>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [isIssuing, setIsIssuing] = useState(false);
  const [revokingId, setRevokingId] = useState<string | null>(null);
  const [ttlMinutes, setTtlMinutes] = useState('15');
  const [revokeReason, setRevokeReason] = useState('');
  const [lastIssuedPortalPath, setLastIssuedPortalPath] = useState<string | null>(null);
  const [showDmLinker, setShowDmLinker] = useState(false);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const loadReleases = useCallback(async (assignmentId: string) => {
    setIsLoading(true);
    setApiError(null);
    try {
      const items = await listAssignmentCredentialReleases(assignmentId);
      setReleases(items);
    } catch (err) {
      setApiError(toUiError(err, 'RELEASES_LOAD_FAILED', 'Unable to load credential releases for this seat.', 'Retry or verify your permissions.'));
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    if (!assignment) return;
    setTtlMinutes('15');
    setRevokeReason('');
    setLastIssuedPortalPath(null);
    setShowDmLinker(false);
    void loadReleases(assignment.assignmentId);
  }, [assignment, loadReleases]);

  const hasQueuedChatDelivery = releases.some((r) => !r.latestChatDelivery);

  useEffect(() => {
    if (!assignment || !hasQueuedChatDelivery) return;
    let polls = 0;
    let cancelled = false;
    const id = window.setInterval(() => {
      polls += 1;
      if (polls > 6) {
        window.clearInterval(id);
        return;
      }
      listAssignmentCredentialReleases(assignment.assignmentId)
        .then((items) => {
          if (!cancelled) setReleases(items);
        })
        .catch(() => {
          // Best-effort status poll; manual Refresh remains available.
        });
    }, 2000);
    return () => {
      cancelled = true;
      window.clearInterval(id);
    };
  }, [assignment, hasQueuedChatDelivery]);

  if (!assignment) return null;

  const needsDmSpaceLink = releases.some(
    (r) =>
      r.latestChatDelivery?.errorCode === 'CHAT_IDENTITY_NOT_MAPPED' ||
      r.latestChatDelivery?.errorCode === 'CHAT_DM_NOT_INITIALIZED'
  );

  const handleIssue = async (e: FormEvent) => {
    e.preventDefault();
    if (isIssuing) return;
    setIsIssuing(true);
    setApiError(null);
    setLastIssuedPortalPath(null);

    const parsedMinutes = Number.parseInt(ttlMinutes, 10);
    const expiresInMinutes =
      Number.isFinite(parsedMinutes) && parsedMinutes >= 1 && parsedMinutes <= 1440
        ? parsedMinutes
        : 15;

    try {
      const issued = await issueCredentialRelease(assignment.assignmentId, { expiresInMinutes });
      setLastIssuedPortalPath(issued.portalPath);
      await loadReleases(assignment.assignmentId);
    } catch (err) {
      setApiError(toUiError(err, 'CREDENTIAL_RELEASE_ISSUE_FAILED', 'Unable to issue a credential release.', 'Verify the service account has a vault reference and is active.'));
    } finally {
      setIsIssuing(false);
    }
  };

  const handleRevoke = async (releaseId: string) => {
    const cleanReason = revokeReason.trim() || 'Revoked by administrator';
    setRevokingId(releaseId);
    setApiError(null);
    try {
      await revokeCredentialRelease(releaseId, { auditReason: cleanReason });
      setRevokeReason('');
      await loadReleases(assignment.assignmentId);
    } catch (err) {
      setApiError(toUiError(err, 'CREDENTIAL_RELEASE_REVOKE_FAILED', 'Unable to revoke credential release.', 'Refresh release status and try again.'));
    } finally {
      setRevokingId(null);
    }
  };

  return (
    <ModalDialog
      open
      title={`Credential Releases — ${assignment.employeeFullName}`}
      description={`Account: ${assignment.accountIdentifier} (${assignment.accessRole}). Passwords are never sent in Google Chat.`}
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={apiError} />

      <form onSubmit={handleIssue} style={{ display: 'grid', gap: '0.75rem', marginBlockEnd: '1rem' }}>
        <AccessibleField
          id="reissue-ttl-minutes"
          label="New One-Time Release Expiration (Minutes)"
          hint="Issues a protected portal link and dispatches a Google Chat DM notice (1–1440 minutes)."
        >
          {(p) => (
            <Input
              {...p}
              type="number"
              min={1}
              max={1440}
              name="expiresInMinutes"
              value={ttlMinutes}
              onChange={(e) => setTtlMinutes(e.target.value)}
            />
          )}
        </AccessibleField>

        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
          <Button type="submit" variant="primary" disabled={isIssuing || assignment.status !== 'Active'}>
            {isIssuing ? 'Issuing & Queuing Chat Notice...' : 'Issue One-Time Credential Release'}
          </Button>
          <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
            <Button type="button" onClick={() => setShowDmLinker((prev) => !prev)}>
              {showDmLinker || needsDmSpaceLink ? 'Hide DM Linker' : 'Link Google Chat DM'}
            </Button>
            <Button type="button" onClick={() => void loadReleases(assignment.assignmentId)} disabled={isLoading}>
              Refresh
            </Button>
          </div>
        </div>

        {lastIssuedPortalPath ? (
          <p role="status" data-testid="issued-portal-path" style={{ margin: 0, fontSize: '0.8125rem' }}>
            Release queued for Google Chat. Protected portal link: <code>{lastIssuedPortalPath}</code>
          </p>
        ) : null}
      </form>

      {showDmLinker || needsDmSpaceLink ? (
        <EmployeeChatSpaceLinker
          employeeId={assignment.employeeId}
          employeeFullName={assignment.employeeFullName}
          onLinked={() => void loadReleases(assignment.assignmentId)}
        />
      ) : null}

      <div style={{ display: 'grid', gap: '0.75rem', maxHeight: '22rem', overflowY: 'auto' }}>
        {isLoading ? (
          <p role="status" style={{ margin: 0 }}>Loading releases...</p>
        ) : releases.length === 0 ? (
          <p style={{ margin: 0, fontSize: '0.875rem', color: 'var(--text-muted)' }}>
            No credential releases have been issued for this seat yet.
          </p>
        ) : (
          releases.map((rel) => (
            <div key={rel.releaseId} style={{ display: 'grid', gap: '0.5rem' }}>
              <CredentialReleaseStatus release={rel} />
              {rel.lifecycleStatus === 'Pending' ? (
                <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', flexWrap: 'wrap' }}>
                  <Input
                    aria-label={`Revocation reason for release ${rel.releaseId}`}
                    placeholder="Revocation reason (e.g., Issued in error)"
                    value={revokeReason}
                    onChange={(e) => setRevokeReason(e.target.value)}
                    style={{ flex: 1 }}
                  />
                  <Button
                    type="button"
                    variant="danger"
                    disabled={revokingId === rel.releaseId}
                    onClick={() => void handleRevoke(rel.releaseId)}
                  >
                    {revokingId === rel.releaseId ? 'Revoking...' : 'Revoke Release'}
                  </Button>
                </div>
              ) : null}
            </div>
          ))
        )}
      </div>

      <div style={{ display: 'flex', justifyContent: 'flex-end', marginBlockStart: '1rem' }}>
        <Button type="button" onClick={onClose}>
          Close
        </Button>
      </div>
    </ModalDialog>
  );
}
