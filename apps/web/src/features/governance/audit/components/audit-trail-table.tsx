'use client';

import Link from 'next/link';
import { useState } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
import { CursorPagination } from '@/components/tables/cursor-pagination';
import { Badge } from '@/components/ui/badge';
import { formatIsoDate } from '@/lib/utils/dates';
import { searchAuditEvents, type AuditEventSummaryDto } from '../api/audit.client';

const APPEND_ONLY_ENTITIES = new Set(['Payment', 'NotificationDelivery', 'AuditEvent']);

export interface AuditTrailTableProps {
  readonly entityId?: string;
  readonly entityType?: string;
  readonly initialItems: ReadonlyArray<AuditEventSummaryDto>;
  readonly initialNextCursor: string | null;
  readonly initialHasMore: boolean;
}

export function AuditTrailTable({
  entityId, entityType,
  initialItems,
  initialNextCursor,
  initialHasMore
}: AuditTrailTableProps) {
  const [items, setItems] = useState(initialItems);
  const [nextCursor, setNextCursor] = useState(initialNextCursor);
  const [hasMore, setHasMore] = useState(initialHasMore);
  const [entityFilter, setEntityFilter] = useState(entityType ?? '');

  const runSearch = async (cursor?: string) => {
    const page = await searchAuditEvents({
      entityId,
      entityType: entityFilter.trim() || undefined,
      cursor
    });
    setItems(page.items);
    setNextCursor(page.nextCursor);
    setHasMore(page.hasMore);
  };

  return (
    <div className="eq-panel eq-register">
      <h2>Audit trail</h2>
      <div style={{ display: 'flex', justifyContent: 'flex-end', marginBlockEnd: '0.75rem' }}>
        <Link href="/governance/outbox" className="eq-btn" style={{ textDecoration: 'none' }}>
          Dead-Letter Outbox Queue
        </Link>
      </div>
      {entityId ? <div className="flex flex-wrap justify-between gap-3">
        <span>Showing changes for {entityType} · {entityId}</span>
        <Link href="/governance/audit">Clear filters</Link>
      </div> : <FilterToolbar
        searchLabel="Filter by Entity Type"
        query={entityFilter}
        onQueryChange={setEntityFilter}
        onSubmitSearch={() => void runSearch()}
        onReset={() => {
          setEntityFilter('');
          setItems(initialItems);
          setNextCursor(initialNextCursor);
          setHasMore(initialHasMore);
        }}
      />}
      <DataTable
        caption="Immutable Transactional Audit Ledger"
        rows={items}
        getRowKey={(ev) => ev.id}
        columns={[
          { key: 'command', header: 'Command', isRowHeader: true, render: (ev) => ev.commandName },
          { key: 'actor', secondary: true, header: 'Actor', render: (ev) => `${ev.actorType}:${ev.actorId}` },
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
          { key: 'when', secondary: true, header: 'Occurred (UTC)', render: (ev) => formatIsoDate(ev.occurredAtUtc) },
          {
            key: 'restore',
            header: 'Inspect & Restore',
            render: (ev) => (
              <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center', flexWrap: 'wrap' }}>
                <Link className="eq-btn no-underline" href={'/governance/audit?eventId=' + encodeURIComponent(ev.id) +
                  (entityId ? '&entityId=' + encodeURIComponent(entityId) + '&entityType=' + encodeURIComponent(entityType ?? '') : '') +
                  '#selected-record'}
                  aria-label={`Inspect changes for ${ev.commandName}`}>
                  Inspect Changes
                </Link>
                {ev.targetEntityType &&
                ev.targetEntityId &&
                !APPEND_ONLY_ENTITIES.has(ev.targetEntityType) ? (
                  <Link
                    href={`/governance/audit/restore/${encodeURIComponent(ev.targetEntityType)}/${encodeURIComponent(ev.targetEntityId)}`}
                    aria-label={`Inspect Versions for safe restore of ${ev.targetEntityType} ${ev.targetEntityId}`}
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
    </div>
  );
}
