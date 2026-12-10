import Link from 'next/link';
import { WorkspaceDataError } from '@/components/ui/workspace-panel';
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
      <header>
        <h1 id="main-heading" tabIndex={-1}>Services & access</h1>
        <p className="mt-2 text-sm text-text-muted">Manage the service catalog and employee access assignments.</p>
      </header>
      <WorkspaceDataError error={list.error} />
      <div className={selectedId ? 'eq-detail-split' : undefined}>
        {list.data ? <ServiceCatalogTable initialServices={list.data.items} /> : <div />}
        {selectedId ? (
          <section className="eq-panel flex flex-col gap-3" aria-label="Selected service" id="selected-record">
            <div className="flex flex-wrap gap-4 text-sm font-semibold text-brand-accent">
              <Link href="/access/services">Close details</Link>
              {selected?.data ? <Link href={'/access/services/' + selectedId}>Open full record</Link> : null}
            </div>
            <WorkspaceDataError error={selected?.error ?? null} />
            {selected?.data ? <ServiceDetailHeader key={selectedId} initialService={selected.data} embedded /> : null}
            <WorkspaceDataError error={assignments?.error ?? null} />
            {assignments?.data ? <AccessAssignmentMatrix key={selectedId} initialAssignments={assignments.data} /> : null}
          </section>
        ) : null}
      </div>
    </div>
  );
}
