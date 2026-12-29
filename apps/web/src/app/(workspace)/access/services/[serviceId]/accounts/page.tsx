import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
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
  const id = encodeURIComponent(serviceId);
  const [service, accounts] = await Promise.all([
    serverApiFetch<ApiSchema<'ServiceDto'>>('/api/v1/access/services/' + id),
    serverApiFetch<ReadonlyArray<ApiSchema<'ServiceAccountDto'>>>('/api/v1/access/service-accounts?serviceId=' + id)
  ]);

  return (
    <div>
      <Link href="/access/services">Back to services</Link>
      <PageHeading tag="Services / Logins" title={service.data ? `Logins for ${service.data.name}` : 'Service unavailable'}
        description="Save the email address and password people use. Passwords are encrypted, and only the employee you send one to can open it." />
      <WorkspaceDataError error={service.error ?? accounts.error} />
      {service.data && accounts.data && <div className="eq-panel">
        <Link href={'/access/services/' + id}>See who has access</Link>
        <ServiceAccountTable key={serviceId} initialAccounts={accounts.data} service={service.data} />
      </div>}
    </div>
  );
}
