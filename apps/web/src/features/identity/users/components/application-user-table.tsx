'use client';

import { useState, type FormEvent } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import {
  emergencyDisableUser,
  revokeUserSessions,
  type ApplicationUserSummary
} from '../api/users.client';

export interface ApplicationUserTableProps {
  readonly initialUsers: ReadonlyArray<ApplicationUserSummary>;
}

export function ApplicationUserTable({ initialUsers }: ApplicationUserTableProps) {
  const [users, setUsers] = useState<ReadonlyArray<ApplicationUserSummary>>(initialUsers);
  const [selectedUser, setSelectedUser] = useState<ApplicationUserSummary | null>(null);
  const [actionMode, setActionMode] = useState<'revoke' | 'disable'>('revoke');
  const [auditReason, setAuditReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleConfirm = async (e: FormEvent) => {
    e.preventDefault();
    if (!selectedUser) return;
    if (auditReason.trim().length < 5) {
      setReasonError('Enter an audit reason of at least 5 characters.');
      return;
    }

    try {
      if (actionMode === 'disable') {
        const res = await emergencyDisableUser(selectedUser.id, auditReason.trim());
        setUsers((prev) =>
          prev.map((u) => (u.id === selectedUser.id ? { ...u, userStatus: res.newStatus, activeSessionCount: 0 } : u))
        );
      } else {
        await revokeUserSessions(selectedUser.id, auditReason.trim());
        setUsers((prev) =>
          prev.map((u) => (u.id === selectedUser.id ? { ...u, activeSessionCount: 0 } : u))
        );
      }
      setSelectedUser(null);
      setAuditReason('');
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <div>
      <UnderstandableErrorSummary error={apiError} />
      <DataTable
        caption="Application Users & Effective Login Eligibility"
        rows={users}
        getRowKey={(u) => u.id}
        columns={[
          { key: 'businessId', header: 'User ID', isRowHeader: true, render: (u) => u.businessId },
          { key: 'email', header: 'Workspace Email', render: (u) => u.email },
          {
            key: 'status',
            header: 'Platform Status',
            render: (u) => (
              <Badge variant={u.userStatus === 'Enabled' ? 'success' : 'danger'}>{u.userStatus}</Badge>
            )
          },
          {
            key: 'registry',
            header: 'Login Registry',
            render: (u) => <Badge variant="accent">{u.registryDesiredStatus}</Badge>
          },
          {
            key: 'sessions',
            header: 'Active Sessions',
            align: 'end',
            render: (u) => String(u.activeSessionCount)
          },
          {
            key: 'actions',
            header: 'Security Actions',
            render: (u) => (
              <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                <Button
                  type="button"
                  aria-label={`Revoke sessions for ${u.email}`}
                  onClick={() => {
                    setActionMode('revoke');
                    setSelectedUser(u);
                  }}
                >
                  Revoke Sessions
                </Button>
                <Button
                  type="button"
                  variant="danger"
                  aria-label={`Emergency disable ${u.email}`}
                  onClick={() => {
                    setActionMode('disable');
                    setSelectedUser(u);
                  }}
                >
                  Emergency Disable
                </Button>
              </div>
            )
          }
        ]}
      />

      <ModalDialog
        open={selectedUser !== null}
        title={actionMode === 'disable' ? 'Emergency Disable User' : 'Revoke Active Sessions'}
        description={selectedUser ? `Target account: ${selectedUser.email}` : undefined}
        onClose={() => setSelectedUser(null)}
      >
        <form onSubmit={handleConfirm}>
          <AccessibleField id="identity-audit-reason" label="Audit Reason" error={reasonError} required>
            {(ariaProps) => (
              <Input
                {...ariaProps}
                name="auditReason"
                value={auditReason}
                onChange={(e) => {
                  setAuditReason(e.target.value);
                  if (reasonError) setReasonError(null);
                }}
                required
              />
            )}
          </AccessibleField>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
            <Button type="button" autoFocus onClick={() => setSelectedUser(null)}>
              Cancel
            </Button>
            <Button type="submit" variant={actionMode === 'disable' ? 'danger' : 'primary'}>
              Confirm Audited Action
            </Button>
          </div>
        </form>
      </ModalDialog>
    </div>
  );
}
