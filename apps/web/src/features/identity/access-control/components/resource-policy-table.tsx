'use client';

import { useMemo, useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import type { ApplicationUserSummaryDto } from '../../users/api/users.client';
import {
  deleteResourcePolicy,
  listResourcePolicies,
  type ResourcePolicyDto
} from '../api/access-control.client';
import { CreateResourcePolicyModal } from './create-resource-policy-modal';

export interface ResourcePolicyTableProps {
  readonly initialPolicies: ReadonlyArray<ResourcePolicyDto>;
  readonly users: ReadonlyArray<ApplicationUserSummaryDto>;
}

export function ResourcePolicyTable({ initialPolicies, users }: ResourcePolicyTableProps) {
  const [policies, setPolicies] = useState<ReadonlyArray<ResourcePolicyDto>>(initialPolicies);
  const [createOpen, setCreateOpen] = useState(false);
  const [deleteTarget, setDeleteTarget] = useState<ResourcePolicyDto | null>(null);
  const [deleteReason, setDeleteReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [isDeleting, setIsDeleting] = useState(false);

  const userById = useMemo(
    () => new Map(users.map((u) => [u.id, u] as const)),
    [users]
  );

  const reloadPolicies = async () => {
    const page = await listResourcePolicies();
    setPolicies(page.items);
  };

  const handleDeleteConfirm = async (e: FormEvent) => {
    e.preventDefault();
    if (!deleteTarget || isDeleting) return;

    const reason = deleteReason.trim();
    if (reason.length < 10) {
      setReasonError('Audit reason must be at least 10 characters.');
      return;
    }

    setReasonError(null);
    setApiError(null);
    setIsDeleting(true);
    try {
      await deleteResourcePolicy(deleteTarget.id, reason);
      await reloadPolicies();
      setStatusMessage(`Deleted ABAC policy for ${deleteTarget.operationCode}.`);
      setDeleteTarget(null);
      setDeleteReason('');
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to delete resource policy.' }, 500)
      );
    } finally {
      setIsDeleting(false);
    }
  };

  return (
    <section aria-labelledby="abac-policies-heading">
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBlockEnd: '0.75rem' }}>
        <h2 id="abac-policies-heading" style={{ margin: 0 }}>
          Scoped ABAC Resource Policies
        </h2>
        <Button type="button" variant="primary" onClick={() => setCreateOpen(true)}>
          Create Policy
        </Button>
      </div>

      <UnderstandableErrorSummary error={apiError} />
      {statusMessage ? (
        <div role="status" style={{ marginBlockEnd: '0.75rem', fontSize: '0.875rem' }}>
          {statusMessage}
        </div>
      ) : null}

      <DataTable
        caption="ABAC Resource Policies (Explicit Deny Overrides Allow)"
        rows={policies}
        getRowKey={(p) => p.id}
        columns={[
          {
            key: 'user',
            header: 'User',
            isRowHeader: true,
            render: (p) => {
              const u = userById.get(p.applicationUserId);
              return u ? `${u.businessId} (${u.email})` : p.applicationUserId;
            }
          },
          {
            key: 'effect',
            header: 'Effect',
            render: (p) => (
              <Badge variant={p.effect === 'Deny' ? 'danger' : 'success'}>{p.effect}</Badge>
            )
          },
          { key: 'operation', header: 'Operation', render: (p) => <code>{p.operationCode}</code> },
          { key: 'resourceType', header: 'Resource Type', render: (p) => <code>{p.resourceType}</code> },
          { key: 'pattern', header: 'Resource ID Pattern', render: (p) => <code>{p.resourceIdPattern}</code> },
          {
            key: 'actions',
            header: 'Actions',
            render: (p) => (
              <Button
                type="button"
                variant="danger"
                aria-label={`Delete policy ${p.operationCode} for ${p.resourceType}`}
                onClick={() => {
                  setApiError(null);
                  setReasonError(null);
                  setDeleteReason('');
                  setDeleteTarget(p);
                }}
              >
                Delete
              </Button>
            )
          }
        ]}
      />

      <CreateResourcePolicyModal
        open={createOpen}
        users={users}
        onClose={() => setCreateOpen(false)}
        onCreated={async () => {
          await reloadPolicies();
          setStatusMessage('Created scoped ABAC resource policy.');
        }}
      />

      <ModalDialog
        open={deleteTarget !== null}
        title="Delete ABAC Resource Policy"
        description={
          deleteTarget
            ? `Remove ${deleteTarget.effect} policy on ${deleteTarget.operationCode} (${deleteTarget.resourceType}/${deleteTarget.resourceIdPattern}).`
            : undefined
        }
        onClose={() => {
          if (!isDeleting) setDeleteTarget(null);
        }}
      >
        <form onSubmit={handleDeleteConfirm}>
          <AccessibleField id="abac-delete-reason" label="Deletion Audit Reason" hint="Minimum 10 characters" error={reasonError} required>
            {(aria) => (
              <Input
                {...aria}
                value={deleteReason}
                onChange={(e) => {
                  setDeleteReason(e.target.value);
                  if (reasonError) setReasonError(null);
                }}
              />
            )}
          </AccessibleField>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
            <Button type="button" disabled={isDeleting} onClick={() => setDeleteTarget(null)}>
              Cancel
            </Button>
            <Button type="submit" variant="danger" disabled={isDeleting}>
              {isDeleting ? 'Deleting...' : 'Confirm Delete'}
            </Button>
          </div>
        </form>
      </ModalDialog>
    </section>
  );
}
