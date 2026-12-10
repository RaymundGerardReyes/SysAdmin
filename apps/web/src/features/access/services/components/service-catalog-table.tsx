'use client';

import Link from 'next/link';
import { useState, type FormEvent } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { CreatorAttribution } from '@/components/status/creator-attribution';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { createService, type ServiceDto } from '../api/services.client';

export interface ServiceCatalogTableProps {
  readonly initialServices: ReadonlyArray<ServiceDto>;
}

export function ServiceCatalogTable({ initialServices }: ServiceCatalogTableProps) {
  const [services, setServices] = useState<ReadonlyArray<ServiceDto>>(initialServices);
  const [name, setName] = useState('');
  const [category, setCategory] = useState('SaaS');
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleCreate = async (e: FormEvent) => {
    e.preventDefault();
    setApiError(null);
    try {
      const created = await createService({
        businessId: null,
        name: name.trim(),
        category: category.trim(),
        providerVendor: null,
        portalUrl: null,
        notes: null
      });
      setServices((prev) => [
        {
          id: created.id,
          businessId: created.businessId,
          name: created.name,
          category: category.trim(),
          providerVendor: null,
          portalUrl: null,
          status: created.status,
          notes: null,
          rowVersion: created.rowVersion,
          createdByActorId: created.createdByActorId,
          createdByDisplayName: created.createdByDisplayName,
          createdAtUtc: created.createdAtUtc
        },
        ...prev
      ]);
      setName('');
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <div>
      <details className="mb-4">
        <summary className="eq-btn eq-btn-primary mb-3">Add service</summary>
        <form
          onSubmit={handleCreate}
          aria-labelledby="register-svc-heading"
          style={{
            background: 'var(--surface-card)',
            border: '1px solid var(--border-subtle)',
            borderRadius: '0.75rem',
            padding: '1.25rem',
            marginBlockEnd: '1.5rem'
          }}
        >
          <h2 id="register-svc-heading" style={{ margin: '0 0 0.5rem', fontSize: '1.125rem' }}>
            Register SaaS / Infrastructure Service
          </h2>
          <p style={{ margin: '0 0 1rem', fontSize: '0.8125rem', color: 'var(--text-muted)' }}>
            Service ID (<code>SVC-00001+</code>) and internal <code>UUIDv7</code> are generated automatically and remain immutable.
          </p>
          <UnderstandableErrorSummary error={apiError} />
          <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(13rem, 1fr))', gap: '0 1rem' }}>
            <AccessibleField id="svc-name" label="Service Name" required>
              {(p) => <Input {...p} name="name" value={name} onChange={(e) => setName(e.target.value)} required />}
            </AccessibleField>
            <AccessibleField id="svc-cat" label="Category" required>
              {(p) => <Input {...p} name="category" value={category} onChange={(e) => setCategory(e.target.value)} required />}
            </AccessibleField>
          </div>
          <Button type="submit" variant="primary">
            Register Service
          </Button>
        </form>
      </details>

      <DataTable
        caption="Managed External Services Catalog"
        rows={services}
        getRowKey={(s) => s.id}
        columns={[
          {
            key: 'name',
            header: 'Service',
            isRowHeader: true,
            render: (s) => <Link href={`/access/services?serviceId=${encodeURIComponent(s.id)}#selected-record`}>{s.name}</Link>
          },
          { key: 'code', header: 'Service ID', render: (s) => <code>{s.businessId}</code> },
          { key: 'cat', header: 'Category', render: (s) => s.category },
          {
            key: 'status',
            header: 'Catalog Status',
            render: (s) => <Badge variant={s.status === 'Active' ? 'success' : 'neutral'}>{s.status}</Badge>
          },
          {
            key: 'addedBy',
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
            header: 'Vendor Accounts',
            render: (s) => (
              <Link href={`/access/services/${encodeURIComponent(s.id)}/accounts`}>
                Manage Accounts ({s.businessId})
              </Link>
            )
          }
        ]}
      />
    </div>
  );
}
