'use client';

import Link from 'next/link';
import { useState } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
import { CursorPagination } from '@/components/tables/cursor-pagination';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { formatIsoDate } from '@/lib/utils/dates';
import { searchAuditEvents, type AuditEventSummaryDto } from '../api/audit.client';
import { AuditEventDetailDrawer } from './audit-event-detail-drawer';

const APPEND_ONLY_ENTITIES = new Set(['Payment', 'NotificationDelivery', 'AuditEvent']);

export interface AuditTrailTableProps {
  readonly initialItems: ReadonlyArray<AuditEventSummaryDto>;
  readonly initialNextCursor: string | null;
  readonly initialHasMore: boolean;
}

export function AuditTrailTable({
  initialItems,
  initialNextCursor,
  initialHasMore
}: AuditTrailTableProps) {
  const [items, setItems] = useState(initialItems);
  const [nextCursor, setNextCursor] = useState(initialNextCursor);
  const [hasMore, setHasMore] = useState(initialHasMore);
  const [entityFilter, setEntityFilter] = useState('');
  const [inspectEventId, setInspectEventId] = useState<string | null>(null);

  const runSearch = async (cursor?: string) => {
    const page = await searchAuditEvents({
      entityType: entityFilter.trim() || undefined,
      cursor
    });
    setItems(page.items);
    setNextCursor(page.nextCursor);
    setHasMore(page.hasMore);
  };

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'flex-end', marginBlockEnd: '0.75rem' }}>
        <Link href="/governance/outbox" className="eq-btn" style={{ textDecoration: 'none' }}>
          Dead-Letter Outbox Queue
        </Link>
      </div>
      <FilterToolbar
        searchLabel="Filter by Entity Type"
        query={entityFilter}
        onQueryChange={setEntityFilter}
        onSubmitSearch={() => void runSearch()}
        onReset={() => {
          setEntityFilter('');
          setItems(initialItems);
        }}
      />
      <DataTable
        caption="Immutable Transactional Audit Ledger"
        rows={items}
        getRowKey={(ev) => ev.id}
        columns={[
          { key: 'command', header: 'Command', isRowHeader: true, render: (ev) => ev.commandName },
          { key: 'actor', header: 'Actor', render: (ev) => `${ev.actorType}:${ev.actorId}` },
          {
            key: 'entity',
            header: 'Target Entity',
            render: (ev) =>
              ev.targetEntityType ? `${ev.targetEntityType} (${ev.targetEntityId ?? '—'})` : '—'
          },
          {
            key: 'status',
            header: 'Result',
            render: (ev) => (
              <Badge variant={ev.resultStatus === 'Succeeded' ? 'success' : 'danger'}>
                {ev.resultStatus}
              </Badge>
            )
          },
          { key: 'when', header: 'Occurred (UTC)', render: (ev) => formatIsoDate(ev.occurredAtUtc) },
          {
            key: 'restore',
            header: 'Inspect & Restore',
            render: (ev) => (
              <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', flexWrap: 'wrap' }}>
                <Button
                  type="button"
                  aria-label={`Inspect changes for ${ev.commandName}`}
                  onClick={() => setInspectEventId(ev.id)}
                >
                  Inspect Changes
                </Button>
                {ev.targetEntityType &&
                ev.targetEntityId &&
                !APPEND_ONLY_ENTITIES.has(ev.targetEntityType) ? (
                  <Link
                    href={`/governance/audit/restore/${encodeURIComponent(ev.targetEntityType)}/${encodeURIComponent(ev.targetEntityId)}`}
                    aria-label={`Safe restore ${ev.targetEntityType} ${ev.targetEntityId}`}
                  >
                    Inspect Versions
                  </Link>
                ) : (
                  <span style={{ color: 'var(--text-muted)', fontSize: '0.8125rem' }}>Append-only</span>
                )}
              </div>
            )
          }
        ]}
      />
      <CursorPagination
        hasMore={hasMore}
        nextCursor={nextCursor}
        onNext={(cursor) => void runSearch(cursor)}
      />
      {inspectEventId ? (
        <AuditEventDetailDrawer
          auditEventId={inspectEventId}
          onClose={() => setInspectEventId(null)}
        />
      ) : null}
    </div>
  );
}
