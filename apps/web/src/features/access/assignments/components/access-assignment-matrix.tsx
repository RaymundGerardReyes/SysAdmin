'use client';

import { useState } from 'react';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
import { DataTable } from '@/components/tables/data-table';
import { AccountVsAccessBadge } from '@/components/status/account-vs-access-badge';
import { Button } from '@/components/ui/button';
import { formatIsoDate } from '@/lib/utils/dates';
import { CredentialReleasesModal } from '@/features/access/credentials/components/credential-releases-modal';
import type { ServiceAccountDto } from '@/features/access/accounts/api/service-accounts.client';
import type { ServiceEmployeeAccessItemDto } from '../api/assignments.client';
import { GrantAccessModal } from './grant-access-modal';
import { RemoveAccessModal } from './remove-access-modal';

export interface AccessAssignmentMatrixProps {
  readonly scopedServiceId?: string;
  readonly scopedServiceLabel?: string;
  readonly initialAssignments: ReadonlyArray<ServiceEmployeeAccessItemDto>;
  readonly initialServiceAccounts?: ReadonlyArray<ServiceAccountDto>;
}

export function AccessAssignmentMatrix({
  initialAssignments,
  scopedServiceId,
  scopedServiceLabel,
  initialServiceAccounts = []
}: AccessAssignmentMatrixProps) {
  const [query, setQuery] = useState('');
  const [assignments, setAssignments] =
    useState<ReadonlyArray<ServiceEmployeeAccessItemDto>>(initialAssignments);
  const [isGrantOpen, setIsGrantOpen] = useState(false);
  const [removeTarget, setRemoveTarget] = useState<ServiceEmployeeAccessItemDto | null>(null);
  const [credentialTarget, setCredentialTarget] = useState<ServiceEmployeeAccessItemDto | null>(null);

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'flex-end', marginBlockEnd: '1rem' }}>
        <Button type="button" variant="primary" onClick={() => setIsGrantOpen(true)}>
          Give people access
        </Button>
      </div>

      <FilterToolbar searchLabel="Search by employee or login"
        query={query} onQueryChange={setQuery} onReset={() => setQuery('')} />
      <DataTable
        caption="People with access"
        rows={assignments.filter((a) => [a.employeeFullName, a.employeeBusinessId, a.accountIdentifier, a.assignmentId]
          .some((field) => field.toLowerCase().includes(query.trim().toLowerCase())))}
        getRowKey={(a) => a.assignmentId}
        columns={[
          {
            key: 'employee',
            header: 'Employee',
            isRowHeader: true,
            render: (a) => `${a.employeeFullName} (${a.employeeBusinessId})`
          },
          { key: 'account', header: 'Login', render: (a) => a.accountIdentifier },
          { key: 'role', header: 'Role', render: (a) => a.accessRole },
          {
            key: 'status',
            header: 'Status',
            render: (a) => (
              <AccountVsAccessBadge
                externalAccountStatus={a.externalAccountStatus ?? 'Active'}
                employeeAccessStatus={a.status}
                isSharedAccount={a.isSharedAccount}
              />
            )
          },
          { key: 'granted', secondary: true, header: 'Granted', render: (a) => formatIsoDate(a.grantedAtUtc) },
          {
            key: 'actions',
            header: 'Actions',
            render: (a) =>
              a.status !== 'Removed' ? (
                <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                  {a.status === 'Active' ? (
                    <Button
                      type="button"
                      aria-label={`Send login to ${a.employeeFullName}`}
                      onClick={() => setCredentialTarget(a)}
                    >
                      Send login
                    </Button>
                  ) : null}
                  <Button
                    type="button"
                    variant="danger"
                    aria-label={`Remove access for ${a.employeeFullName}`}
                    onClick={() => setRemoveTarget(a)}
                  >
                    Remove access
                  </Button>
                </div>
              ) : (
                <span style={{ color: 'var(--text-muted)' }}>Access removed</span>
              )
          }
        ]}
      />

      <GrantAccessModal
        open={isGrantOpen}
        scopedServiceId={scopedServiceId}
        scopedServiceLabel={scopedServiceLabel}
        onClose={() => setIsGrantOpen(false)}
        existingAssignments={assignments}
        initialServiceAccounts={initialServiceAccounts}
        onGranted={(granted) =>
          setAssignments((prev) => [
            {
              assignmentId: granted.assignmentId,
              serviceId: granted.serviceId,
              serviceAccountId: granted.serviceAccountId,
              accountIdentifier: granted.accountIdentifier ?? 'Newly Granted Account',
              isSharedAccount: granted.isSharedAccount ?? false,
              employeeId: granted.employeeId,
              employeeBusinessId: granted.employeeBusinessId ?? 'EMP-NEW',
              employeeFullName: granted.employeeFullName ?? 'Assigned Employee',
              accessRole: granted.accessRole,
              status: granted.status,
              grantedAtUtc: new Date().toISOString(),
              rowVersion: granted.rowVersion,
              externalAccountStatus: 'Active'
            },
            ...prev
          ])
        }
      />

      <RemoveAccessModal key={removeTarget?.assignmentId}
        assignment={removeTarget}
        onClose={() => setRemoveTarget(null)}
        onRemoved={(assignmentId) =>
          setAssignments((prev) =>
            prev.map((a) => (a.assignmentId === assignmentId ? { ...a, status: 'Removed' } : a))
          )
        }
      />

      <CredentialReleasesModal
        assignment={credentialTarget}
        onClose={() => setCredentialTarget(null)}
      />
    </div>
  );
}
