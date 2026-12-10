'use client';

import { useState } from 'react';
import { AlertBanner } from '@/components/ui/alert-banner';
import { CreatorAttribution } from '@/components/status/creator-attribution';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import type { ServiceDto } from '../api/services.client';
import { EditServiceModal } from './edit-service-modal';

export interface ServiceDetailHeaderProps {
  readonly embedded?: boolean;
  readonly initialService: ServiceDto;
}

export function ServiceDetailHeader({ initialService, embedded = false }: ServiceDetailHeaderProps) {
  const [service, setService] = useState<ServiceDto>(initialService);
  const [editOpen, setEditOpen] = useState(false);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);

  const Heading = embedded ? 'h2' : 'h1';

  return (
    <div style={{ marginBlockEnd: '1.25rem' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '1rem', flexWrap: 'wrap' }}>
        <div>
          <Heading id={embedded ? undefined : 'main-heading'} tabIndex={-1} style={{ margin: 0 }}>
            {service.name} ({service.businessId})
          </Heading>
          <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', marginBlockStart: '0.35rem', flexWrap: 'wrap' }}>
            <Badge variant={service.status === 'Active' ? 'success' : 'neutral'}>{service.status}</Badge>
            <span style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>
              {service.category}{service.providerVendor ? ` · ${service.providerVendor}` : ''} · v{String(service.rowVersion)}
            </span>
          </div>
          <div style={{ display: 'flex', gap: '1.25rem', alignItems: 'center', marginBlockStart: '0.5rem', flexWrap: 'wrap', fontSize: '0.8125rem' }}>
            <div>
              <span style={{ color: 'var(--text-muted)' }}>Service UUID (UUIDv7): </span>
              <code>{service.id}</code>
            </div>
            <div style={{ display: 'flex', gap: '0.35rem', alignItems: 'baseline' }}>
              <span style={{ color: 'var(--text-muted)' }}>Added by:</span>
              <CreatorAttribution
                displayName={service.createdByDisplayName}
                actorId={service.createdByActorId}
                createdAtUtc={service.createdAtUtc}
              />
            </div>
          </div>
        </div>
        <Button type="button" variant="primary" onClick={() => setEditOpen(true)}>
          Edit Service
        </Button>
      </div>

      {statusMessage ? (
        <div style={{ marginBlockStart: '0.75rem' }}>
          <AlertBanner tone="success" title={statusMessage} />
        </div>
      ) : null}

      {editOpen ? (
        <EditServiceModal
          open={editOpen}
          service={service}
          onClose={() => setEditOpen(false)}
          onUpdated={(next) => {
            setService(next);
            setStatusMessage(`Updated service ${next.name} (v${String(next.rowVersion)}).`);
          }}
        />
      ) : null}
    </div>
  );
}
