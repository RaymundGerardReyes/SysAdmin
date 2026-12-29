import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { AccessAssignmentMatrix } from '@/features/access/assignments/components/access-assignment-matrix';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function AccessAssignmentsPage({
  searchParams
}: {
  readonly searchParams: Promise<{ serviceId?: string }>;
}) {
  const { serviceId: requestedServiceId } = await searchParams;
  const servicesPage = await serverApiFetch<ApiSchema<'CursorPageOfServiceDto'>>(
    '/api/v1/access/services'
  );
  const services = servicesPage.data?.items ?? [];
  const selected = requestedServiceId === undefined ? services[0] : services.find((s) => s.id === requestedServiceId);
  if (!selected) {
    return (
      <div>
        <PageHeading tag="Services" title="Service unavailable"
          description="Choose a service from the list to see its logins and the people who use it." />
        <WorkspaceDataError error={servicesPage.error} />
        <Link href="/access/services">Back to services</Link>
      </div>
    );
  }

  const selectedServiceId = selected.id;
  const [assignmentsRes, accountsRes] = await Promise.all([
        serverApiFetch<ReadonlyArray<ApiSchema<'ServiceEmployeeAccessItemDto'>>>(
          `/api/v1/access/assignments/by-service/${encodeURIComponent(selectedServiceId)}`
        ),
        serverApiFetch<ReadonlyArray<ApiSchema<'ServiceAccountDto'>>>(
          `/api/v1/access/service-accounts?serviceId=${encodeURIComponent(selectedServiceId)}`
        )
      ]);

  return (
    <div>
      <PageHeading tag="Services" title="Who has access"
        description={`Choose a service to see who can use it. Showing ${selected.name}.`} />
      {services.length > 0 ? (
        <nav aria-label="Choose a service" style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', marginBlockEnd: '1.25rem' }}>
          {services.map((svc) => {
            const active = svc.id === selectedServiceId;
            return (
              <Link
                key={svc.id}
                href={`/access/assignments?serviceId=${encodeURIComponent(svc.id)}`}
                className={active ? 'eq-btn eq-btn-primary' : 'eq-btn'}
                aria-current={active ? 'page' : undefined}
                style={{ textDecoration: 'none' }}
              >
                {svc.name}
              </Link>
            );
          })}
        </nav>
      ) : null}
      <WorkspaceDataError error={assignmentsRes.error} />
      <WorkspaceDataError error={accountsRes.error} />
      <AccessAssignmentMatrix scopedServiceId={selectedServiceId}
        scopedServiceLabel={`${selected.name} (${selected.businessId})`}
        key={selectedServiceId}
        initialAssignments={assignmentsRes.data ?? []}
        initialServiceAccounts={accountsRes.data ?? []}
      />
      <p className="mt-5 text-sm">
        <Link href={`/access/services/${encodeURIComponent(selectedServiceId)}/accounts`}>Manage the logins for {selected.name}</Link>
      </p>
    </div>
  );
}
