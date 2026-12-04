'use client';

import { useState, type FormEvent } from 'react';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  emergencyDisableUser,
  listApplicationUsers,
  reactivateApplicationUser,
  revokeUserSessions,
  type ApplicationUserSummaryDto
} from '../api/users.client';
import {
  UserSecurityActionModal,
  type UserSecurityActionMode
} from './user-security-action-modal';

export interface ApplicationUserTableProps {
  readonly initialUsers: ReadonlyArray<ApplicationUserSummaryDto>;
}

export function ApplicationUserTable({ initialUsers }: ApplicationUserTableProps) {
  const [users, setUsers] = useState<ReadonlyArray<ApplicationUserSummaryDto>>(initialUsers);
  const [selectedUser, setSelectedUser] = useState<ApplicationUserSummaryDto | null>(null);
  const [actionMode, setActionMode] = useState<UserSecurityActionMode>('revoke');
  const [auditReason, setAuditReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const openActionModal = (user: ApplicationUserSummaryDto, mode: UserSecurityActionMode) => {
    setApiError(null);
    setReasonError(null);
    setAuditReason('');
    setActionMode(mode);
    setSelectedUser(user);
  };

  const refreshUsersOrPatch = async (
    updater: (prev: ReadonlyArray<ApplicationUserSummaryDto>) => ReadonlyArray<ApplicationUserSummaryDto>
  ) => {
    try {
      const page = await listApplicationUsers();
      setUsers(page.items);
    } catch {
      setUsers(updater);
    }
  };

  const handleConfirm = async (e: FormEvent) => {
    e.preventDefault();
    if (!selectedUser || isSubmitting) return;

    const trimmedReason = auditReason.trim();
    if (trimmedReason.length < 5) {
      setReasonError('Enter an audit reason of at least 5 characters.');
      return;
    }

    setApiError(null);
    setStatusMessage(null);
    setIsSubmitting(true);

    try {
      if (actionMode === 'disable') {
        const res = await emergencyDisableUser(selectedUser.id, trimmedReason);
        await refreshUsersOrPatch((prev) =>
          prev.map((u) => (u.id === selectedUser.id ? { ...u, status: res.newStatus } : u))
        );
        setStatusMessage(`Emergency disabled ${selectedUser.email} and revoked active sessions.`);
      } else if (actionMode === 'reactivate') {
        await reactivateApplicationUser(
          selectedUser.id,
          Number(selectedUser.rowVersion ?? 1),
          trimmedReason
        );
        await refreshUsersOrPatch((prev) =>
          prev.map((u) =>
            u.id === selectedUser.id
              ? { ...u, status: 'Active', rowVersion: Number(u.rowVersion ?? 1) + 1 }
              : u
          )
        );
        setStatusMessage(`Reactivated ${selectedUser.email}.`);
      } else {
        const res = await revokeUserSessions(selectedUser.id, trimmedReason);
        await refreshUsersOrPatch((prev) => prev);
        setStatusMessage(
          `Revoked ${String(res.revokedSessionCount ?? 0)} active session(s) for ${selectedUser.email}.`
        );
      }

      setSelectedUser(null);
      setAuditReason('');
    } catch (err) {
      if (err instanceof ApiClientError) {
        setApiError(err.translated);
      } else {
        setApiError(
          translateProblemDetails(
            { detail: err instanceof Error ? err.message : 'Unexpected network error. Please retry.' },
            500
          )
        );
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div>
      <UnderstandableErrorSummary error={apiError} />
      {statusMessage && (
        <div
          role="status"
          style={{
            marginBlockEnd: '1rem',
            padding: '0.75rem 1rem',
            borderRadius: '0.5rem',
            border: '1px solid var(--border-subtle)',
            background: 'var(--surface-card)',
            fontSize: '0.875rem'
          }}
        >
          {statusMessage}
        </div>
      )}

      <DataTable
        caption="Application Users & Effective Login Eligibility"
        rows={users}
        getRowKey={(u) => u.id}
        columns={[
          { key: 'businessId', header: 'User ID', isRowHeader: true, render: (u) => u.businessId },
          { key: 'displayName', header: 'Name', render: (u) => u.displayName },
          { key: 'email', header: 'Workspace Email', render: (u) => u.email },
          {
            key: 'status',
            header: 'Platform Status',
            render: (u) => (
              <Badge variant={u.status === 'Active' ? 'success' : 'danger'}>{u.status}</Badge>
            )
          },
          {
            key: 'registry',
            header: 'Login Registry',
            render: (u) => (
              <Badge variant={u.registryDesiredStatus === 'Enabled' ? 'accent' : 'danger'}>
                {u.registryDesiredStatus}
              </Badge>
            )
          },
          {
            key: 'google',
            header: 'Google OIDC',
            render: (u) => (
              <Badge variant={u.hasGoogleIdentity ? 'success' : 'accent'}>
                {u.hasGoogleIdentity ? 'Bound' : 'Unbound'}
              </Badge>
            )
          },
          {
            key: 'actions',
            header: 'Security Actions',
            render: (u) => (
              <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                <Button
                  type="button"
                  aria-label={`Revoke sessions for ${u.email}`}
                  onClick={() => openActionModal(u, 'revoke')}
                >
                  Revoke Sessions
                </Button>
                {u.status === 'Active' ? (
                  <Button
                    type="button"
                    variant="danger"
                    aria-label={`Emergency disable ${u.email}`}
                    onClick={() => openActionModal(u, 'disable')}
                  >
                    Emergency Disable
                  </Button>
                ) : (
                  u.employmentStanding !== 'Terminated' && (
                    <Button
                      type="button"
                      variant="primary"
                      aria-label={`Reactivate ${u.email}`}
                      onClick={() => openActionModal(u, 'reactivate')}
                    >
                      Reactivate
                    </Button>
                  )
                )}
              </div>
            )
          }
        ]}
      />

      <UserSecurityActionModal
        user={selectedUser}
        actionMode={actionMode}
        auditReason={auditReason}
        reasonError={reasonError}
        isSubmitting={isSubmitting}
        onAuditReasonChange={(val) => {
          setAuditReason(val);
          if (reasonError) setReasonError(null);
        }}
        onClose={() => setSelectedUser(null)}
        onConfirm={handleConfirm}
      />
    </div>
  );
}
