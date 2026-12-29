'use client';

import { useState } from 'react';
import type { ServiceDto } from '../../services/api/services.client';
import { DataTable } from '@/components/tables/data-table';
import { AccountVsAccessBadge } from '@/components/status/account-vs-access-badge';
import { VerificationStatusBadge } from '@/components/status/verification-status-badge';
import { Button } from '@/components/ui/button';
import { formatLocalDate } from '@/lib/utils/dates';
import type { ServiceAccountDto } from '../api/service-accounts.client';
import { CreateServiceAccountModal } from './create-service-account-modal';
import { EditServiceAccountModal } from './edit-service-account-modal';
import { ExternalAccountStatusModal } from './external-account-status-modal';
import { ProviderVerificationModal } from './provider-verification-modal';

export interface ServiceAccountTableProps {
  readonly initialAccounts: ReadonlyArray<ServiceAccountDto>;
  readonly service: Pick<ServiceDto, 'id' | 'name' | 'businessId'>;
}

export function ServiceAccountTable({ initialAccounts, service }: ServiceAccountTableProps) {
  const [accounts, setAccounts] = useState<ReadonlyArray<ServiceAccountDto>>(initialAccounts);
  const [verifyTarget, setVerifyTarget] = useState<ServiceAccountDto | null>(null);
  const [statusTarget, setStatusTarget] = useState<ServiceAccountDto | null>(null);
  const [editTarget, setEditTarget] = useState<ServiceAccountDto | null>(null);
  const [isCreateOpen, setIsCreateOpen] = useState(false);

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'flex-end', marginBlockEnd: '1rem' }}>
        <Button type="button" variant="primary" onClick={() => setIsCreateOpen(true)}>
          Add login
        </Button>
      </div>
      <DataTable
        caption={`Logins for ${service.name}`}
        emptyMessage="No logins yet. Choose Add login to save the email and password people use."
        rows={accounts}
        getRowKey={(a) => a.id}
        columns={[
          { key: 'identifier', header: 'Email or username', isRowHeader: true, render: (a) => (
            <>{a.accountIdentifier}<small className="block font-normal text-text-muted">{a.displayLabel}</small></>
          ) },
          {
            key: 'password',
            header: 'Password',
            render: (a) => a.hasStoredPassword
              ? <>Saved<small className="block text-text-muted">{formatLocalDate(a.passwordUpdatedAtUtc)}</small></>
              : <span className="text-text-muted">None saved</span>
          },
          {
            key: 'state',
            header: 'Status',
            render: (a) => (
              <div className="flex flex-wrap items-center gap-1.5">
                <AccountVsAccessBadge externalAccountStatus={a.externalStatus} isSharedAccount={a.isSharedAccount} />
                <VerificationStatusBadge status={a.verificationStatus} />
              </div>
            )
          },
          {
            key: 'seats',
            header: 'People using it',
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
                  aria-label={`Edit login details for ${a.accountIdentifier}`}
                  onClick={() => setEditTarget(a)}
                >
                  Edit login
                </Button>
                <Button
                  type="button"
                  aria-label={`Confirm login works for ${a.accountIdentifier}`}
                  onClick={() => setVerifyTarget(a)}
                >
                  Confirm login
                </Button>
                <Button
                  type="button"
                  aria-label={`Change status for ${a.accountIdentifier}`}
                  onClick={() => setStatusTarget(a)}
                >
                  Change status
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
          onUpdated={(updated, passwordChanged) =>
            setAccounts((prev) =>
              prev.map((a) =>
                a.id === updated.id
                  ? {
                      ...a,
                      displayLabel: updated.displayLabel,
                      hasStoredPassword: updated.hasStoredPassword,
                      passwordUpdatedAtUtc: !updated.hasStoredPassword ? null
                        : passwordChanged ? new Date().toISOString() : a.passwordUpdatedAtUtc,
                      rowVersion: updated.rowVersion
                    }
                  : a
              )
            )
          }
        />
      ) : null}

      {isCreateOpen && <CreateServiceAccountModal
        open
        service={service}
        onClose={() => setIsCreateOpen(false)}
        onCreated={(created) =>
          setAccounts((prev) => [
            {
              id: created.id,
              serviceId: created.serviceId,
              serviceBusinessId: service.businessId,
              serviceName: service.name,
              accountIdentifier: created.accountIdentifier,
              displayLabel: created.displayLabel,
              isSharedAccount: created.isSharedAccount,
              hasStoredPassword: created.hasStoredPassword,
              passwordUpdatedAtUtc: created.hasStoredPassword ? new Date().toISOString() : null,
              externalStatus: created.externalStatus,
              verificationStatus: created.verificationStatus,
              verifiedAtUtc: null,
              activeAssignmentCount: 0,
              rowVersion: created.rowVersion
            },
            ...prev
          ])
        }
      />}
    </div>
  );
}
