import Link from 'next/link';
import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { AuditTrailTable } from '@/features/governance/audit/components/audit-trail-table';
import { AuditEventDetailDrawer } from '@/features/governance/audit/components/audit-event-detail-drawer';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function GovernanceAuditPage({
  searchParams
}: {
  readonly searchParams: Promise<{ eventId?: string | string[]; entityType?: string; entityId?: string }>;
}) {
  const { eventId, entityType, entityId } = await searchParams;
  const selected = typeof eventId === 'string' && eventId ? eventId : null;
  const scoped = typeof entityId === 'string' && typeof entityType === 'string' && entityId && entityType;
  const filter = scoped ? '?' + new URLSearchParams({ targetEntityType: entityType, targetEntityId: entityId }) : '';
  const list = await serverApiFetch<ApiSchema<'CursorPageOfAuditEventSummaryDto'>>('/api/v1/governance/audit/events' + filter);

  return (
    <div>
      <PageHeading tag="Administration" title="Change history"
        description="Inspect who changed what, when and why. Compare earlier versions before restoring fields." />
      <WorkspaceDataError error={list.error} />
      <div className={selected ? 'eq-detail-split' : undefined}>
        {list.data ? <AuditTrailTable key={filter} entityId={scoped ? entityId : undefined}
          entityType={scoped ? entityType : undefined} initialItems={list.data.items} initialNextCursor={list.data.nextCursor} initialHasMore={list.data.hasMore} /> : <div />}
        {selected ? (
          <section id="selected-record" aria-label="Selected record" className="eq-panel flex flex-col gap-3">
            <Link className="text-sm font-semibold text-brand-accent" href={scoped ? '/governance/audit?' + new URLSearchParams({ entityType, entityId }) : '/governance/audit'}>Close details</Link>
            <AuditEventDetailDrawer key={selected} auditEventId={selected} />
          </section>
        ) : null}
      </div>
    </div>
  );
}
