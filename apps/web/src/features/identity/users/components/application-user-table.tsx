'use client';

import Link from 'next/link';
import { useState, type FormEvent } from 'react';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { RegisterHeader } from '@/components/ui/register-header';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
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
  suspendApplicationUser,
  type ApplicationUserSummaryDto
} from '../api/users.client';
import { CreateUserModal } from './create-user-modal';
import { EditUserModal } from './edit-user-modal';
import { RebindGoogleIdentityModal } from './rebind-google-identity-modal';
import { UserSecurityActionModal, type UserSecurityActionMode } from './user-security-action-modal';

export interface ApplicationUserTableProps {
  readonly initialUsers: ReadonlyArray<ApplicationUserSummaryDto>;
}

export function ApplicationUserTable({ initialUsers }: ApplicationUserTableProps) {
  const [query, setQuery] = useState('');
  const [users, setUsers] = useState<ReadonlyArray<ApplicationUserSummaryDto>>(initialUsers);
  const [selectedUser, setSelectedUser] = useState<ApplicationUserSummaryDto | null>(null);
  const [actionMode, setActionMode] = useState<UserSecurityActionMode>('revoke');
  const [createOpen, setCreateOpen] = useState(false);
  const [editTarget, setEditTarget] = useState<ApplicationUserSummaryDto | null>(null);
  const [rebindTarget, setRebindTarget] = useState<ApplicationUserSummaryDto | null>(null);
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
      } else if (actionMode === 'suspend') {
        const res = await suspendApplicationUser(selectedUser.id, Number(selectedUser.rowVersion ?? 1), trimmedReason);
        await refreshUsersOrPatch((prev) =>
          prev.map((u) => (u.id === selectedUser.id ? { ...u, status: res.status, rowVersion: res.rowVersion } : u))
        );
        setStatusMessage(
          `Suspended ${selectedUser.email} and revoked ${String(res.revokedSessionCount ?? 0)} active session(s).`
        );
      } else if (actionMode === 'reactivate') {
        await reactivateApplicationUser(selectedUser.id, Number(selectedUser.rowVersion ?? 1), trimmedReason);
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
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: err instanceof Error ? err.message : 'Unexpected network error.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  const filtered = users.filter((u) => [u.displayName, u.email, u.businessId].some((v) =>
    v.toLowerCase().includes(query.trim().toLowerCase())));
  return (
    <div className="eq-panel eq-register">
      <RegisterHeader title="Users" count={filtered.length} action="Create User" onClick={() => setCreateOpen(true)} />
      <FilterToolbar searchLabel="Search accounts by name, email or ID" query={query} onQueryChange={setQuery}
        onReset={() => setQuery('')} />
      <UnderstandableErrorSummary error={apiError} />
      {statusMessage ? (
        <div role="status" style={{ marginBlockEnd: '1rem', padding: '0.75rem 1rem', borderRadius: '0.5rem', border: '1px solid var(--border-subtle)', background: 'var(--surface-card)', fontSize: '0.875rem' }}>
          {statusMessage}
        </div>
      ) : null}

      <DataTable
        caption="EduQuest users and whether they can sign in"
        rows={filtered}
        getRowKey={(u) => u.id}
        columns={[
          { key: 'businessId', header: 'User ID', isRowHeader: true, render: (u) => u.businessId },
          { key: 'displayName', header: 'Name', render: (u) => u.displayName },
          { key: 'email', header: 'Workspace Email', render: (u) => u.email },
          {
            key: 'status',
            header: 'Status',
            render: (u) => <Badge variant={u.status === 'Active' ? 'success' : 'danger'}>{u.status}</Badge>
          },
          {
            key: 'registry', secondary: true,
            header: 'Allowed to sign in',
            render: (u) => <Badge variant={u.registryDesiredStatus === 'Enabled' ? 'accent' : 'danger'}>{u.registryDesiredStatus}</Badge>
          },
          {
            key: 'google', secondary: true,
            header: 'Google account',
            render: (u) => <Badge variant={u.hasGoogleIdentity ? 'success' : 'accent'}>{u.hasGoogleIdentity ? 'Linked' : 'Not linked yet'}</Badge>
          },
          {
            key: 'actions',
            header: 'Actions',
            render: (u) => (
              <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                <Button type="button" aria-label={`Edit user ${u.email}`} onClick={() => setEditTarget(u)}>
                  Edit
                </Button>
                <Link className="eq-btn no-underline" href={'/identity/users?userId=' + encodeURIComponent(u.id) + '#selected-record'}
                  aria-label={`Roles & sign-ins for ${u.email}`}>
                  Roles &amp; sign-ins
                </Link>
                <details className="w-full">
                  <summary className="py-2 font-semibold text-brand-accent">Security actions</summary>
                  <div className="flex flex-wrap gap-2">
                    <Button type="button" aria-label={`Sign out everywhere: ${u.email}`} onClick={() => openActionModal(u, 'revoke')}>Sign out everywhere</Button>
                    <Button type="button" aria-label={`Change Google account for ${u.email}`} onClick={() => setRebindTarget(u)}>Change Google account</Button>
                    {u.status === 'Active' ? (
                      <>
                        <Button type="button" aria-label={`Suspend ${u.email}`} onClick={() => openActionModal(u, 'suspend')}>
                          Suspend
                        </Button>
                        <Button type="button" variant="danger" aria-label={`Emergency disable ${u.email}`} onClick={() => openActionModal(u, 'disable')}>
                          Emergency Disable
                        </Button>
                      </>
                    ) : (
                      u.employmentStanding !== 'Terminated' && (
                        <Button type="button" variant="primary" aria-label={`Reactivate ${u.email}`} onClick={() => openActionModal(u, 'reactivate')}>
                          Reactivate
                        </Button>
                      )
                    )}
                  </div>
                </details>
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
      {createOpen ? (
        <CreateUserModal
          open={createOpen}
          onClose={() => setCreateOpen(false)}
          onCreated={async (created) => {
            await refreshUsersOrPatch((prev) => prev);
            setStatusMessage(`Created user ${created.businessId} (${created.email}).`);
          }}
        />
      ) : null}
      {editTarget ? (
        <EditUserModal
          user={editTarget}
          onClose={() => setEditTarget(null)}
          onUpdated={async (updated) => {
            await refreshUsersOrPatch((prev) =>
              prev.map((u) => (u.id === updated.id ? { ...u, displayName: updated.displayName, rowVersion: updated.rowVersion } : u))
            );
            setStatusMessage(`Updated user ${updated.displayName}.`);
          }}
        />
      ) : null}
      {rebindTarget ? (
        <RebindGoogleIdentityModal
          user={rebindTarget}
          onClose={() => setRebindTarget(null)}
          onRebound={async (email, revoked) => {
            await refreshUsersOrPatch((prev) => prev.map((u) => (u.email === email ? { ...u, hasGoogleIdentity: true } : u)));
            setStatusMessage(`Rebound Google identity for ${email} (revoked ${revoked} session(s)).`);
          }}
        />
      ) : null}
    </div>
  );
}
