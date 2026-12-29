'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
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
  type UserSessionSummaryDto
} from '../api/users.client';
import { UserRolesPanel } from './user-roles-panel';
import { UserSessionsPanel } from './user-sessions-panel';

export interface UserSessionsAndRolesDrawerProps {
  readonly userId: string;
}

const toUiError = (err: unknown, fallback: string) =>
  err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: fallback }, 500);

export function UserSessionsAndRolesDrawer({ userId }: UserSessionsAndRolesDrawerProps) {
  const [detail, setDetail] = useState<ApplicationUserDetailDto | null>(null);
  const [sessions, setSessions] = useState<ReadonlyArray<UserSessionSummaryDto>>([]);
  const [allRoles, setAllRoles] = useState<ReadonlyArray<RoleSummaryDto>>([]);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);

  const loadData = useCallback(async () => {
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
      setApiError(toUiError(err, 'This user’s roles and sign-in activity could not be loaded.'));
    } finally {
      setLoading(false);
    }
  }, [userId]);

  useEffect(() => {
    setLoading(true);
    setDetail(null);
    setStatusMessage(null);
    void loadData();
  }, [loadData]);

  const { assignedRoles, availableRoles } = useMemo(() => {
    const owned = new Set(detail?.roles.map((name) => name.toLowerCase()) ?? []);
    const isOwned = (r: RoleSummaryDto) => owned.has(r.code.toLowerCase()) || owned.has(r.name.toLowerCase());
    return { assignedRoles: allRoles.filter(isOwned), availableRoles: allRoles.filter((r) => !isOwned(r)) };
  }, [allRoles, detail]);

  const saveChange = async (change: () => Promise<unknown>, success: string, failure: string) => {
    setBusy(true);
    setApiError(null);
    setStatusMessage(null);
    try {
      await change();
      setStatusMessage(success);
      await loadData();
      return true;
    } catch (err) {
      setApiError(toUiError(err, failure));
      return false;
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="flex flex-col gap-4">
      <div>
        <h2>{detail?.displayName ?? 'User details'}</h2>
        {detail && <p className="text-sm text-text-muted">{detail.email}</p>}
      </div>
      <UnderstandableErrorSummary error={apiError} />
      {statusMessage && <p role="status" className="text-sm font-semibold">{statusMessage}</p>}
      {loading ? <p>Loading roles and sign-in activity...</p> : detail && (
        <>
          <UserSessionsPanel sessions={sessions} />
          <UserRolesPanel email={detail.email} assignedRoles={assignedRoles} availableRoles={availableRoles} busy={busy}
            onAssign={(role) => saveChange(() => assignUserRole(userId, role.id), `${role.name} role added.`, 'The role could not be added.')}
            onRemove={(role, reason) => saveChange(() => revokeUserRole(userId, role.id, reason), `${role.name} role removed.`, 'The role could not be removed.')} />
        </>
      )}
    </div>
  );
}
