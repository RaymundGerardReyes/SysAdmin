import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ServiceAccountTable } from '@/features/access/accounts/components/service-account-table';
import { AccessAssignmentMatrix } from '@/features/access/assignments/components/access-assignment-matrix';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function AccessAssignmentsPage({
  searchParams
}: {
  readonly searchParams: Promise<{ serviceId?: string }>;
}) {
  const { serviceId: requestedServiceId } = await searchParams;
  const { data: servicesPage } = await serverApiFetch<ApiSchema<'CursorPageOfServiceDto'>>(
    '/api/v1/access/services'
  );
  const services = servicesPage?.items ?? [];
  const selectedServiceId =
    (requestedServiceId && services.some((s) => s.id === requestedServiceId)
      ? requestedServiceId
      : services[0]?.id) ?? undefined;

  const [assignmentsRes, accountsRes] = selectedServiceId
    ? await Promise.all([
        serverApiFetch<ReadonlyArray<ApiSchema<'ServiceEmployeeAccessItemDto'>>>(
          `/api/v1/access/assignments/by-service/${encodeURIComponent(selectedServiceId)}`
        ),
        serverApiFetch<ReadonlyArray<ApiSchema<'ServiceAccountDto'>>>(
          `/api/v1/access/service-accounts?serviceId=${encodeURIComponent(selectedServiceId)}`
        )
      ])
    : [
        { data: [] as ReadonlyArray<ApiSchema<'ServiceEmployeeAccessItemDto'>> },
        { data: [] as ReadonlyArray<ApiSchema<'ServiceAccountDto'>> }
      ];

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Access Entitlements & Shared Account Matrix
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1rem' }}>
        Manage internal employee seats distinctly from external provider account lifecycles.
      </p>
      {services.length > 0 ? (
        <nav aria-label="Filter access matrix by service" style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', marginBlockEnd: '1.25rem' }}>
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
      <AccessAssignmentMatrix
        key={selectedServiceId ?? 'none'}
        initialAssignments={assignmentsRes.data ?? []}
        initialServiceAccounts={accountsRes.data ?? []}
      />
      <section aria-labelledby="all-sa-heading" style={{ marginBlockStart: '2rem' }}>
        <h2 id="all-sa-heading">Registered Service Accounts</h2>
        <ServiceAccountTable
          key={selectedServiceId ?? 'none'}
          initialAccounts={accountsRes.data ?? []}
          defaultServiceId={selectedServiceId}
        />
      </section>
    </div>
  );
}
