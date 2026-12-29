import { PageHeading, WorkspaceDataError, WorkspacePanel } from '@/components/ui/workspace-panel';
import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { AccessAssignmentMatrix } from '@/features/access/assignments/components/access-assignment-matrix';
import { ServiceAccountTable } from '@/features/access/accounts/components/service-account-table';
import { ServiceDetailHeader } from '@/features/access/services/components/service-detail-header';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function ServiceDetailPage({
  params
}: {
  readonly params: Promise<{ serviceId: string }>;
}) {
  const { serviceId } = await params;
  const [serviceRes, assignmentsRes, accountsRes] = await Promise.all([
    serverApiFetch<ApiSchema<'ServiceDto'>>(`/api/v1/access/services/${encodeURIComponent(serviceId)}`),
    serverApiFetch<ReadonlyArray<ApiSchema<'ServiceEmployeeAccessItemDto'>>>(
      `/api/v1/access/assignments/by-service/${encodeURIComponent(serviceId)}`
    ),
    serverApiFetch<ReadonlyArray<ApiSchema<'ServiceAccountDto'>>>(
      `/api/v1/access/service-accounts?serviceId=${encodeURIComponent(serviceId)}`
    )
  ]);

  if (!serviceRes.data) {
    return (
      <div>
        <PageHeading tag="Services" title="Service unavailable"
          description="Choose a service from the list to see its logins and the people who use it." />
        <WorkspaceDataError error={serviceRes.error} />
        <Link href="/access/services">Back to services</Link>
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-5">
      <Link href="/access/services">Back to services</Link>
      <ServiceDetailHeader key={serviceId} initialService={serviceRes.data} />
      <WorkspacePanel title="1. Logins" subtitle={`The email addresses and passwords used to sign in to ${serviceRes.data.name}.`}>
        <WorkspaceDataError error={accountsRes.error} />
        {accountsRes.data && <ServiceAccountTable key={serviceId} initialAccounts={accountsRes.data} service={serviceRes.data} />}
      </WorkspacePanel>
      <WorkspacePanel title="2. People with access" subtitle="Employees who may use one of the logins above.">
        <WorkspaceDataError error={assignmentsRes.error} />
        {assignmentsRes.data && <AccessAssignmentMatrix key={serviceId} scopedServiceId={serviceId}
          scopedServiceLabel={`${serviceRes.data.name} (${serviceRes.data.businessId})`}
          initialAssignments={assignmentsRes.data} />}
      </WorkspacePanel>
    </div>
  );
}
