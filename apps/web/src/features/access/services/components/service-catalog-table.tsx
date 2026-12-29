'use client';

import Link from 'next/link';
import { useState, type ReactNode } from 'react';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
import { RegisterHeader } from '@/components/ui/register-header';
import { DataTable } from '@/components/tables/data-table';
import { CreatorAttribution } from '@/components/status/creator-attribution';
import { Badge } from '@/components/ui/badge';
import type { ServiceDto } from '../api/services.client';
import { CreateServiceDialog } from './create-service-dialog';

export interface ServiceCatalogTableProps {
  readonly children?: ReactNode;
  readonly selectedId?: string | null;
  readonly initialServices: ReadonlyArray<ServiceDto>;
}

export function ServiceCatalogTable({ initialServices, selectedId, children }: ServiceCatalogTableProps) {
  const [query, setQuery] = useState('');
  const [creating, setCreating] = useState(false);
  const [services, setServices] = useState<ReadonlyArray<ServiceDto>>(initialServices);

  const filtered = services.filter((item) =>
    [item.name, item.businessId, item.category].some((value) => value.toLowerCase().includes(query.trim().toLowerCase())));
  const showDetails = selectedId && (!query.trim() || filtered.some((item) => item.id === selectedId));
  return (
    <div className={showDetails ? 'eq-detail-split' : undefined}>
      <div className="eq-panel eq-register">
        <RegisterHeader title="Service catalog" count={filtered.length} action="Add service" onClick={() => setCreating(true)} />
        <FilterToolbar searchLabel="Search services by name, ID or category" query={query}
          onQueryChange={setQuery} onReset={() => setQuery('')} />
        {creating && <CreateServiceDialog onClose={() => setCreating(false)}
          onCreated={(created) => {
            setServices((prev) => [created, ...prev]);
            setQuery('');
            setCreating(false);
          }} />}

        <DataTable
          caption="Managed External Services Catalog"
          rows={filtered}
          getRowKey={(s) => s.id}
          columns={[
            {
              key: 'name',
              header: 'Service',
              isRowHeader: true,
              render: (s) => <Link href={`/access/services?serviceId=${encodeURIComponent(s.id)}#selected-record`}>{s.name}</Link>
            },
            { key: 'code', header: 'Service ID', render: (s) => <code>{s.businessId}</code> },
            { key: 'cat', secondary: true, header: 'Category', render: (s) => s.category },
            {
              key: 'status',
              header: 'Catalog Status',
              render: (s) => <Badge variant={s.status === 'Active' ? 'success' : 'neutral'}>{s.status}</Badge>
            },
            {
              key: 'addedBy', secondary: true,
              header: 'Added By',
              render: (s) => (
                <CreatorAttribution
                  displayName={s.createdByDisplayName}
                  actorId={s.createdByActorId}
                  createdAtUtc={s.createdAtUtc}
                />
              )
            },
            {
              key: 'accounts',
              header: 'Logins',
              render: (s) => (
                <Link href={`/access/services/${encodeURIComponent(s.id)}/accounts`}>
                  Manage logins ({s.businessId})
                </Link>
              )
            }
          ]}
        />
      </div>
    {showDetails && children}
    </div>
  );
}
