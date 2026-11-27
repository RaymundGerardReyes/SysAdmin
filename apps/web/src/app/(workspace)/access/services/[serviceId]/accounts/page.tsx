import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ServiceAccountTable } from '@/features/access/accounts/components/service-account-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function ServiceAccountsPage({
  params
}: {
  readonly params: Promise<{ serviceId: string }>;
}) {
  const { serviceId } = await params;
  const { data } = await serverApiFetch<ReadonlyArray<ApiSchema<'ServiceAccountDto'>>>(
    `/api/v1/access/service-accounts?serviceId=${encodeURIComponent(serviceId)}`
  );

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href={`/access/services/${encodeURIComponent(serviceId)}`}>Back to Service Overview</Link>
      </p>
      <h1 id="main-heading" tabIndex={-1}>
        Vendor Service Accounts
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1.25rem' }}>
        Credentials store vault references only; shared accounts require explicit protection before deactivation.
      </p>
      <ServiceAccountTable initialAccounts={data ?? []} />
    </div>
  );
}
