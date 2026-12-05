'use client';

import { useState } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { AccountVsAccessBadge } from '@/components/status/account-vs-access-badge';
import { VerificationStatusBadge } from '@/components/status/verification-status-badge';
import { Button } from '@/components/ui/button';
import type { ServiceAccountDto } from '../api/service-accounts.client';
import { CreateServiceAccountModal } from './create-service-account-modal';
import { EditServiceAccountModal } from './edit-service-account-modal';
import { ExternalAccountStatusModal } from './external-account-status-modal';
import { ProviderVerificationModal } from './provider-verification-modal';

export interface ServiceAccountTableProps {
  readonly initialAccounts: ReadonlyArray<ServiceAccountDto>;
  readonly defaultServiceId?: string;
}

export function ServiceAccountTable({ initialAccounts, defaultServiceId }: ServiceAccountTableProps) {
  const [accounts, setAccounts] = useState<ReadonlyArray<ServiceAccountDto>>(initialAccounts);
  const [verifyTarget, setVerifyTarget] = useState<ServiceAccountDto | null>(null);
  const [statusTarget, setStatusTarget] = useState<ServiceAccountDto | null>(null);
  const [editTarget, setEditTarget] = useState<ServiceAccountDto | null>(null);
  const [isCreateOpen, setIsCreateOpen] = useState(false);

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'flex-end', marginBlockEnd: '1rem' }}>
        <Button type="button" variant="primary" onClick={() => setIsCreateOpen(true)}>
          Register Service Account
        </Button>
      </div>
      <DataTable
        caption="External Provider Service Accounts (Vault References Only — Zero Raw Secrets)"
        rows={accounts}
        getRowKey={(a) => a.id}
        columns={[
          { key: 'identifier', header: 'Account Identifier', isRowHeader: true, render: (a) => a.accountIdentifier },
          { key: 'label', header: 'Display Label', render: (a) => a.displayLabel },
          {
            key: 'vault',
            header: 'Vault Reference',
            render: (a) => <code>{a.credentialVaultRef ?? 'SSO-Federated'}</code>
          },
          {
            key: 'state',
            header: 'External Account State',
            render: (a) => (
              <AccountVsAccessBadge
                externalAccountStatus={a.externalStatus}
                isSharedAccount={a.isSharedAccount}
              />
            )
          },
          {
            key: 'verified',
            header: 'Verification',
            render: (a) => <VerificationStatusBadge status={a.verificationStatus} />
          },
          {
            key: 'seats',
            header: 'Active Seats',
            align: 'end',
            render: (a) => String(a.activeAssignmentCount)
          },
          {
            key: 'actions',
            header: 'Actions',
            render: (a) => (
              <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                <Button
                  type="button"
                  aria-label={`Edit details and vault reference for ${a.accountIdentifier}`}
                  onClick={() => setEditTarget(a)}
                >
                  Edit / Rotate Vault
                </Button>
                <Button
                  type="button"
                  aria-label={`Verify provider status for ${a.accountIdentifier}`}
                  onClick={() => setVerifyTarget(a)}
                >
                  Verify Provider
                </Button>
                <Button
                  type="button"
                  aria-label={`Change external status for ${a.accountIdentifier}`}
                  onClick={() => setStatusTarget(a)}
                >
                  Change Status
                </Button>
              </div>
            )
          }
        ]}
      />

      <ExternalAccountStatusModal
        account={statusTarget}
        onClose={() => setStatusTarget(null)}
        onUpdated={(id, externalStatus, rowVersion) =>
          setAccounts((prev) => prev.map((a) => (a.id === id ? { ...a, externalStatus, rowVersion } : a)))
        }
      />

      <ProviderVerificationModal
        account={verifyTarget}
        onClose={() => setVerifyTarget(null)}
        onVerified={(id, verStatus, extStatus, rowVer) =>
          setAccounts((prev) =>
            prev.map((a) =>
              a.id === id
                ? { ...a, verificationStatus: verStatus, externalStatus: extStatus, rowVersion: rowVer }
                : a
            )
          )
        }
      />

      {editTarget ? (
        <EditServiceAccountModal
          account={editTarget}
          onClose={() => setEditTarget(null)}
          onUpdated={(updated) =>
            setAccounts((prev) =>
              prev.map((a) =>
                a.id === updated.id
                  ? {
                      ...a,
                      displayLabel: updated.displayLabel,
                      credentialVaultRef: updated.credentialVaultRef,
                      rowVersion: updated.rowVersion
                    }
                  : a
              )
            )
          }
        />
      ) : null}

      <CreateServiceAccountModal
        open={isCreateOpen}
        defaultServiceId={defaultServiceId}
        onClose={() => setIsCreateOpen(false)}
        onCreated={(created) =>
          setAccounts((prev) => [
            {
              id: created.id,
              serviceId: created.serviceId,
              serviceBusinessId: 'SVC-LINKED',
              serviceName: 'Managed Service',
              accountIdentifier: created.accountIdentifier,
              displayLabel: created.displayLabel,
              isSharedAccount: created.isSharedAccount,
              credentialVaultRef: null,
              externalStatus: created.externalStatus,
              verificationStatus: created.verificationStatus,
              verifiedAtUtc: null,
              activeAssignmentCount: 0,
              rowVersion: created.rowVersion
            },
            ...prev
          ])
        }
      />
    </div>
  );
}
