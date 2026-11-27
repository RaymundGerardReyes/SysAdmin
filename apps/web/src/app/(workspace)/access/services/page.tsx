import { serverApiFetch } from '@/lib/api/server-fetch';
import { ServiceCatalogTable } from '@/features/access/services/components/service-catalog-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function AccessServicesPage() {
  const { data } = await serverApiFetch<ApiSchema<'CursorPageOfServiceDto'>>(
    '/api/v1/access/services'
  );

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        External Services & SaaS Catalog
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1.25rem' }}>
        Govern external SaaS providers separately from shared vendor accounts and internal employee seats.
      </p>
      <ServiceCatalogTable initialServices={data?.items ?? []} />
    </div>
  );
}
