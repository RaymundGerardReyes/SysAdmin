'use client';

import { useState } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { AccountVsAccessBadge } from '@/components/status/account-vs-access-badge';
import { VerificationStatusBadge } from '@/components/status/verification-status-badge';
import { Button } from '@/components/ui/button';
import type { ServiceAccountDto } from '../api/service-accounts.client';
import { ProviderVerificationModal } from './provider-verification-modal';

export interface ServiceAccountTableProps {
  readonly initialAccounts: ReadonlyArray<ServiceAccountDto>;
}

export function ServiceAccountTable({ initialAccounts }: ServiceAccountTableProps) {
  const [accounts, setAccounts] = useState<ReadonlyArray<ServiceAccountDto>>(initialAccounts);
  const [verifyTarget, setVerifyTarget] = useState<ServiceAccountDto | null>(null);

  return (
    <div>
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
              <Button
                type="button"
                aria-label={`Verify provider status for ${a.accountIdentifier}`}
                onClick={() => setVerifyTarget(a)}
              >
                Verify Provider
              </Button>
            )
          }
        ]}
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
    </div>
  );
}
