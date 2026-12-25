import Link from 'next/link';
import { WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { AuditTrailTable } from '@/features/governance/audit/components/audit-trail-table';
import { AuditEventDetailDrawer } from '@/features/governance/audit/components/audit-event-detail-drawer';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function GovernanceAuditPage({
  searchParams
}: {
  readonly searchParams: Promise<{ eventId?: string | string[] }>;
}) {
  const { eventId } = await searchParams;
  const selected = typeof eventId === 'string' && eventId ? eventId : null;
  const list = await serverApiFetch<ApiSchema<'CursorPageOfAuditEventSummaryDto'>>('/api/v1/governance/audit/events');

  return (
    <div>
      <header>
        <h1 id="main-heading" tabIndex={-1}>Audit & versions</h1>
        <p className="mt-2 text-sm text-text-muted">Inspect recorded changes and open the version comparison for a targeted restore.</p>
      </header>
      <WorkspaceDataError error={list.error} />
      <div className={selected ? 'eq-detail-split' : undefined}>
        {list.data ? <AuditTrailTable initialItems={list.data.items} initialNextCursor={list.data.nextCursor} initialHasMore={list.data.hasMore} /> : <div />}
        {selected ? (
          <section id="selected-record" aria-label="Selected record" className="eq-panel flex flex-col gap-3">
            <Link className="text-sm font-semibold text-brand-accent" href="/governance/audit">Close details</Link>
            <AuditEventDetailDrawer key={selected} auditEventId={selected} />
          </section>
        ) : null}
      </div>
    </div>
  );
}
