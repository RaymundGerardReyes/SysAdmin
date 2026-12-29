import { DataTable } from '@/components/tables/data-table';
import { AccountVsAccessBadge } from '@/components/status/account-vs-access-badge';
import { AlertBanner } from '@/components/ui/alert-banner';
import { formatIsoDate } from '@/lib/utils/dates';
import type { ApiSchema } from '@/types/openapi.generated';

export interface Employee360EntitlementsTabProps {
  readonly entitlements: ApiSchema<'Employee360EntitlementsSummaryDto'> | null | undefined;
}

export function Employee360EntitlementsTab({ entitlements }: Employee360EntitlementsTabProps) {
  const assignments = entitlements?.assignments ?? [];
  const pendingOffboarding = Number(entitlements?.pendingOffboardingCount ?? 0);

  return (
    <section className="eq-panel" aria-labelledby="entitlements-heading">
      <h2 id="entitlements-heading" style={{ marginBlockStart: 0 }}>
        Services this person can use ({assignments.length})
      </h2>

      {pendingOffboarding > 0 ? (
        <AlertBanner tone="warning" title={`${pendingOffboarding} Seat(s) Flagged Pending Offboarding`}>
          Offboarding flagged employee seats for revocation without deactivating shared vendor credentials.
        </AlertBanner>
      ) : null}

      <DataTable
        caption="Employee Service Entitlements"
        rows={assignments}
        getRowKey={(a) => a.assignmentId}
        columns={[
          { key: 'service', header: 'Service', isRowHeader: true, render: (a) => `${a.serviceName} (${a.serviceBusinessId})` },
          { key: 'account', header: 'Login', render: (a) => a.accountIdentifier },
          { key: 'role', secondary: true, header: 'Role', render: (a) => a.accessRole },
          {
            key: 'status',
            header: 'Status',
            render: (a) => (
              <AccountVsAccessBadge
                externalAccountStatus={a.externalAccountStatus}
                employeeAccessStatus={a.status}
                isSharedAccount={a.isSharedAccount}
              />
            )
          },
          { key: 'granted', header: 'Granted', render: (a) => formatIsoDate(a.grantedAtUtc) }
        ]}
      />
    </section>
  );
}
