import { serverApiFetch } from '@/lib/api/server-fetch';
import { ServiceAccountTable } from '@/features/access/accounts/components/service-account-table';
import { AccessAssignmentMatrix } from '@/features/access/assignments/components/access-assignment-matrix';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function AccessAssignmentsPage() {
  const { data: accounts } = await serverApiFetch<ReadonlyArray<ApiSchema<'ServiceAccountDto'>>>(
    '/api/v1/access/service-accounts'
  );

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Access Entitlements & Shared Account Matrix
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1.25rem' }}>
        Manage internal employee seats distinctly from external provider account lifecycles.
      </p>
      <AccessAssignmentMatrix initialAssignments={[]} />
      <section aria-labelledby="all-sa-heading" style={{ marginBlockStart: '2rem' }}>
        <h2 id="all-sa-heading">Registered Service Accounts</h2>
        <ServiceAccountTable initialAccounts={accounts ?? []} />
      </section>
    </div>
  );
}
