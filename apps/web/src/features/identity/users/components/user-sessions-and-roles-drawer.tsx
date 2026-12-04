'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  assignUserRole,
  listRoles,
  revokeUserRole,
  type RoleSummaryDto
} from '../../access-control/api/access-control.client';
import {
  getApplicationUserById,
  listUserSessions,
  type ApplicationUserDetailDto,
  type ApplicationUserSummaryDto,
  type UserSessionSummaryDto
} from '../api/users.client';

export interface UserSessionsAndRolesDrawerProps {
  readonly user: ApplicationUserSummaryDto | null;
  readonly onClose: () => void;
  readonly onRolesChanged?: () => Promise<void> | void;
}

export function UserSessionsAndRolesDrawer({
  user,
  onClose,
  onRolesChanged
}: UserSessionsAndRolesDrawerProps) {
  const [detail, setDetail] = useState<ApplicationUserDetailDto | null>(null);
  const [sessions, setSessions] = useState<ReadonlyArray<UserSessionSummaryDto>>([]);
  const [allRoles, setAllRoles] = useState<ReadonlyArray<RoleSummaryDto>>([]);
  const [roleToAssign, setRoleToAssign] = useState('');
  const [revokeReason, setRevokeReason] = useState('');
  const [loading, setLoading] = useState(false);
  const [busy, setBusy] = useState(false);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);

  const loadData = useCallback(async (userId: string) => {
    setLoading(true);
    setApiError(null);
    try {
      const [userDetail, userSessions, roles] = await Promise.all([
        getApplicationUserById(userId),
        listUserSessions(userId, false),
        listRoles()
      ]);
      setDetail(userDetail);
      setSessions(userSessions);
      setAllRoles(roles);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to load user roles and sessions.' }, 500)
      );
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => {
    if (!user) return;
    setRoleToAssign('');
    setRevokeReason('');
    setStatusMessage(null);
    void loadData(user.id);
  }, [user, loadData]);

  const { assignedRoles, availableRoles } = useMemo(() => {
    const owned = new Set(detail?.roles ?? []);
    const assigned = allRoles.filter((r) => owned.has(r.code) || owned.has(r.name));
    const available = allRoles.filter((r) => !owned.has(r.code) && !owned.has(r.name));
    return { assignedRoles: assigned, availableRoles: available };
  }, [allRoles, detail]);

  const handleAssign = async () => {
    if (!user || !roleToAssign || busy) return;
    setBusy(true);
    setApiError(null);
    try {
      await assignUserRole(user.id, roleToAssign);
      setRoleToAssign('');
      await loadData(user.id);
      await onRolesChanged?.();
      setStatusMessage('Assigned role to user.');
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to assign role.' }, 500)
      );
    } finally {
      setBusy(false);
    }
  };

  const handleRevoke = async (role: RoleSummaryDto) => {
    if (!user || busy) return;
    const reason = revokeReason.trim();
    if (reason.length < 10) {
      setApiError(
        translateProblemDetails(
          { errorCode: 'AUDIT_REASON_REQUIRED', detail: 'Enter a revoke audit reason of at least 10 characters before revoking a role.' },
          400
        )
      );
      return;
    }
    setBusy(true);
    setApiError(null);
    try {
      await revokeUserRole(user.id, role.id, reason);
      setRevokeReason('');
      await loadData(user.id);
      await onRolesChanged?.();
      setStatusMessage(`Revoked role ${role.code}.`);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to revoke role.' }, 500)
      );
    } finally {
      setBusy(false);
    }
  };

  return (
    <ModalDialog
      open={user !== null}
      title={user ? `Sessions & Roles — ${user.displayName}` : 'Sessions & Roles'}
      description={user ? `${user.businessId} · ${user.email}` : undefined}
      onClose={() => {
        if (!busy) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      {statusMessage ? (
        <div role="status" style={{ marginBlockEnd: '0.75rem', fontSize: '0.875rem' }}>
          {statusMessage}
        </div>
      ) : null}

      {loading ? (
        <p>Loading roles and sessions...</p>
      ) : (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <section aria-labelledby="drawer-roles-heading">
            <h2 id="drawer-roles-heading" style={{ fontSize: '1rem', marginBlock: '0 0.5rem' }}>
              Assigned RBAC Roles
            </h2>
            {assignedRoles.length === 0 ? (
              <p style={{ color: 'var(--text-muted)', margin: 0 }}>No roles currently assigned.</p>
            ) : (
              <ul style={{ listStyle: 'none', padding: 0, margin: '0 0 0.75rem', display: 'grid', gap: '0.4rem' }}>
                {assignedRoles.map((r) => (
                  <li key={r.id} style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.5rem' }}>
                    <span>
                      <code>{r.code}</code> — {r.name}
                    </span>
                    <Button
                      type="button"
                      variant="danger"
                      disabled={busy}
                      aria-label={`Revoke role ${r.code}`}
                      onClick={() => handleRevoke(r)}
                    >
                      Revoke
                    </Button>
                  </li>
                ))}
              </ul>
            )}
            <AccessibleField id="drawer-revoke-reason" label="Role Revocation Audit Reason" hint="Required (min 10 chars) before clicking Revoke">
              {(aria) => <Input {...aria} value={revokeReason} onChange={(e) => setRevokeReason(e.target.value)} />}
            </AccessibleField>
            <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'flex-end', marginBlockStart: '0.5rem' }}>
              <div style={{ flex: 1 }}>
                <AccessibleField id="drawer-assign-role" label="Assign Additional Role">
                  {(aria) => (
                    <Select
                      {...aria}
                      value={roleToAssign}
                      onChange={(e) => setRoleToAssign(e.target.value)}
                      options={[
                        { value: '', label: 'Select a role...' },
                        ...availableRoles.map((r) => ({ value: r.id, label: `${r.code} — ${r.name}` }))
                      ]}
                    />
                  )}
                </AccessibleField>
              </div>
              <Button type="button" variant="primary" disabled={busy || !roleToAssign} onClick={handleAssign}>
                Assign Role
              </Button>
            </div>
          </section>

          <section aria-labelledby="drawer-sessions-heading">
            <h2 id="drawer-sessions-heading" style={{ fontSize: '1rem', marginBlock: '0 0.5rem' }}>
              Server-Side Sessions ({sessions.length})
            </h2>
            {sessions.length === 0 ? (
              <p style={{ color: 'var(--text-muted)', margin: 0 }}>No sessions recorded.</p>
            ) : (
              <ul style={{ listStyle: 'none', padding: 0, margin: 0, maxBlockSize: '12rem', overflowY: 'auto', display: 'grid', gap: '0.5rem' }}>
                {sessions.map((s) => (
                  <li key={s.sessionId} style={{ border: '1px solid var(--border-subtle)', borderRadius: '0.5rem', padding: '0.5rem 0.75rem', fontSize: '0.85rem' }}>
                    <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
                      <code>{s.clientIpAddress ?? 'Unknown IP'}</code>
                      <Badge variant={s.isActive ? 'success' : 'danger'}>{s.isActive ? 'Active' : 'Revoked'}</Badge>
                    </div>
                    <div style={{ color: 'var(--text-muted)' }}>
                      Issued: {s.issuedAtUtc} · Expires: {s.expiresAtUtc}
                    </div>
                    {s.revocationReason ? <div>Reason: {s.revocationReason}</div> : null}
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      )}

      <div style={{ display: 'flex', justifyContent: 'flex-end', marginBlockStart: '1rem' }}>
        <Button type="button" disabled={busy} onClick={onClose}>
          Close
        </Button>
      </div>
    </ModalDialog>
  );
}
