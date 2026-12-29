'use client';

import Link from 'next/link';
import { useId, useState } from 'react';
import { Badge } from '@/components/ui/badge';
import { Icon } from '@/components/ui/icon';
import { formatUtcTimestamp } from '@/lib/utils/dates';
import type { NotificationItemDto } from '../../api/notifications.client';
import {
  formatRelativeTime, humanizeEntityType, needsAttention, severityTone, shortenRecordKeys, subjectIcon,
  type NotificationGroup
} from '../notification-presentation';

export interface NotificationRowActions {
  readonly busyIds: ReadonlySet<string>;
  readonly onRead: (items: ReadonlyArray<NotificationItemDto>) => void;
  readonly onDismiss: (item: NotificationItemDto) => void;
  readonly onNavigate?: () => void;
}

function RowActions({ item, related = [], busyIds, onRead, onDismiss, onNavigate }: NotificationRowActions & {
  readonly item: NotificationItemDto; readonly related?: ReadonlyArray<NotificationItemDto>;
}) {
  const unread = [item, ...related].filter((entry) => !entry.isRead);
  const busy = [item, ...related].some((entry) => busyIds.has(entry.id));
  return (
    <div className="eq-alert-actions">
      <Link href={item.actionRoute || '/overview'} className="eq-alert-action eq-alert-open" onClick={onNavigate}>
        Inspect
      </Link>
      {unread.length > 0 && (
        <button type="button" className="eq-alert-action" disabled={busy} onClick={() => onRead(unread)}>
          {unread.length > 1 ? `Mark ${unread.length} Read` : 'Mark Read'}
        </button>
      )}
      {related.length === 0 && (
        <button type="button" className="eq-alert-action" disabled={busy} onClick={() => onDismiss(item)}>
          Dismiss
        </button>
      )}
    </div>
  );
}

function RowMeta({ item }: { readonly item: NotificationItemDto }) {
  return (
    <p className="eq-alert-meta">
      {humanizeEntityType(item.subjectEntityType)} ·{' '}
      <time dateTime={item.occurredAtUtc} title={formatUtcTimestamp(item.occurredAtUtc)} suppressHydrationWarning>
        {formatRelativeTime(item.occurredAtUtc)}
      </time>
    </p>
  );
}

export function NotificationRow({ group, ...actions }: NotificationRowActions & { readonly group: NotificationGroup }) {
  const { latest, earlier } = group;
  const [expanded, setExpanded] = useState(false);
  const earlierId = useId();
  return (
    <li className="eq-alert" data-unread={!latest.isRead || undefined}>
      <span className="eq-alert-icon" data-tone={severityTone(latest.severity)}>
        <Icon name={subjectIcon(latest)} size={17} />
        {!latest.isRead && <span className="eq-alert-dot"><span className="sr-only">Unread</span></span>}
      </span>
      <div className="min-w-0">
        <div className="flex flex-wrap items-center gap-x-2 gap-y-1">
          <strong className="font-semibold wrap-anywhere">{latest.title}</strong>
          {needsAttention(latest) && <Badge tone={severityTone(latest.severity)}>{latest.severity}</Badge>}
        </div>
        <p className="eq-alert-message" title={latest.message}>{shortenRecordKeys(latest.message)}</p>
        <RowMeta item={latest} />
        <RowActions item={latest} related={earlier} {...actions} />
        {earlier.length > 0 && (
          <>
            <button type="button" className="eq-alert-more" aria-expanded={expanded} aria-controls={earlierId}
              onClick={() => setExpanded((open) => !open)}>
              <Icon name="chevron" size={14} />
              {expanded ? 'Hide earlier alerts' : `Show ${earlier.length} earlier`}
            </button>
            <ul id={earlierId} hidden={!expanded} className="eq-alert-earlier">
              {earlier.map((item) => (
                <li key={item.id}>
                  <p className="eq-alert-message" title={item.message}>{shortenRecordKeys(item.message)}</p>
                  <RowMeta item={item} />
                  <RowActions item={item} {...actions} />
                </li>
              ))}
            </ul>
          </>
        )}
      </div>
    </li>
  );
}
