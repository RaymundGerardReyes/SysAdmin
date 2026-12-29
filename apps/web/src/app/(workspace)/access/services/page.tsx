import Link from 'next/link';
import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ServiceCatalogTable } from '@/features/access/services/components/service-catalog-table';
import { ServiceDetailHeader } from '@/features/access/services/components/service-detail-header';
import { AccessAssignmentMatrix } from '@/features/access/assignments/components/access-assignment-matrix';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function ServiceCatalogPage({
  searchParams
}: {
  readonly searchParams: Promise<{ serviceId?: string | string[] }>;
}) {
  const { serviceId } = await searchParams;
  const selectedId = typeof serviceId === 'string' && serviceId ? encodeURIComponent(serviceId) : null;
  const [list, selected] = await Promise.all([
    serverApiFetch<ApiSchema<'CursorPageOfServiceDto'>>('/api/v1/access/services'),
    selectedId ? serverApiFetch<ApiSchema<'ServiceDto'>>('/api/v1/access/services/' + selectedId) : null
  ]);
  const assignments = selected?.data && selectedId
    ? await serverApiFetch<ReadonlyArray<ApiSchema<'ServiceEmployeeAccessItemDto'>>>(
        '/api/v1/access/assignments/by-service/' + selectedId
      )
    : null;

  return (
    <div>
      <PageHeading tag="Services" title="Services & logins"
        description="The tools your team uses, such as Canva or Zoom. Open one to see its logins and who has access." />
      <WorkspaceDataError error={list.error} />
      {list.data && <ServiceCatalogTable initialServices={list.data.items} selectedId={typeof serviceId === 'string' ? serviceId : null}>
        {selectedId ? (
          <section className="eq-panel flex flex-col gap-3" aria-label="Selected service" id="selected-record">
            <div className="flex flex-wrap gap-4 text-sm font-semibold text-brand-accent">
              <Link href="/access/services">Close details</Link>
              {selected?.data ? <Link href={'/access/services/' + selectedId}>Open full record</Link> : null}
            </div>
            <WorkspaceDataError error={selected?.error ?? null} />
            {selected?.data ? <ServiceDetailHeader key={selectedId} initialService={selected.data} embedded /> : null}
            <WorkspaceDataError error={assignments?.error ?? null} />
            {assignments?.data && selected?.data ? <AccessAssignmentMatrix scopedServiceId={selected.data.id} scopedServiceLabel={`${selected.data.name} (${selected.data.businessId})`} key={selectedId} initialAssignments={assignments.data} /> : null}
          </section>
        ) : null}
      </ServiceCatalogTable>}
    </div>
  );
}
