'use client';

import Link from 'next/link';
import { useEffect, useState } from 'react';
import { Badge, type BadgeTone } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { formatIsoDate } from '@/lib/utils/dates';
import {
  dismissNotification,
  markAllNotificationsRead,
  markNotificationRead,
  type NotificationItemDto
} from '../../api/notifications.client';

export interface NotificationListProps {
  readonly initialItems: ReadonlyArray<NotificationItemDto>;
  readonly onUnreadDelta?: (delta: number) => void;
  readonly showMarkAllRead?: boolean;
}

function mapSeverityTone(severity: string): BadgeTone {
  switch (severity) {
    case 'Critical':
      return 'danger';
    case 'Warning':
      return 'warning';
    default:
      return 'info';
  }
}

export function NotificationList({
  initialItems,
  onUnreadDelta,
  showMarkAllRead = true
}: NotificationListProps) {
  const [items, setItems] = useState<ReadonlyArray<NotificationItemDto>>(initialItems);
  const [markingAll, setMarkingAll] = useState(false);

  useEffect(() => {
    setItems(initialItems);
  }, [initialItems]);

  const unreadItemsCount = items.filter((i) => !i.isRead).length;

  const handleMarkRead = async (item: NotificationItemDto) => {
    const res = await markNotificationRead(item.id, false, Number(item.rowVersion ?? 1));
    if (!item.isRead) {
      onUnreadDelta?.(-1);
    }
    setItems((prev) =>
      prev.map((n) =>
        n.id === item.id ? { ...n, isRead: res.isRead, rowVersion: res.rowVersion } : n
      )
    );
  };

  const handleDismiss = async (item: NotificationItemDto) => {
    await dismissNotification(item.id, Number(item.rowVersion ?? 1));
    if (!item.isRead) {
      onUnreadDelta?.(-1);
    }
    setItems((prev) => prev.filter((n) => n.id !== item.id));
  };

  const handleMarkAll = async () => {
    if (markingAll || unreadItemsCount === 0) return;
    setMarkingAll(true);
    try {
      await markAllNotificationsRead();
      onUnreadDelta?.(-unreadItemsCount);
      setItems((prev) =>
        prev.map((n) =>
          n.isRead ? n : { ...n, isRead: true, rowVersion: Number(n.rowVersion ?? 1) + 1 }
        )
      );
    } finally {
      setMarkingAll(false);
    }
  };

  if (items.length === 0) {
    return (
      <p style={{ color: 'var(--text-muted)', margin: 0 }}>
        No active operational alerts in your inbox.
      </p>
    );
  }

  return (
    <div>
      {showMarkAllRead && unreadItemsCount > 0 ? (
        <div style={{ display: 'flex', justifyContent: 'flex-end', marginBlockEnd: '0.75rem' }}>
          <Button type="button" disabled={markingAll} onClick={() => void handleMarkAll()}>
            {markingAll ? 'Marking All Read...' : 'Mark All Read'}
          </Button>
        </div>
      ) : null}
      <ul style={{ listStyle: 'none', padding: 0, margin: 0, display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
        {items.map((item) => (
          <li
            key={item.id}
            style={{
              border: '1px solid var(--border-subtle)',
              borderRadius: '0.75rem',
              padding: '1rem',
              background: item.isRead ? 'var(--surface-card)' : 'var(--surface-muted)'
            }}
          >
            <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '0.75rem', flexWrap: 'wrap' }}>
              <div>
                <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap' }}>
                  <Badge tone={mapSeverityTone(item.severity)}>{item.severity}</Badge>
                  <strong>{item.title}</strong>
                  {!item.isRead ? <Badge tone="accent">Unread</Badge> : null}
                </div>
                <p style={{ margin: '0.375rem 0', fontSize: '0.9375rem' }}>{item.message}</p>
                <p style={{ margin: 0, fontSize: '0.8125rem', color: 'var(--text-muted)' }}>
                  {item.subjectEntityType} · {formatIsoDate(item.occurredAtUtc)}
                </p>
              </div>
              <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                <Link href={item.actionRoute || '/overview'} className="eq-btn" style={{ textDecoration: 'none' }}>
                  Inspect
                </Link>
                {!item.isRead ? (
                  <Button type="button" onClick={() => void handleMarkRead(item)}>
                    Mark Read
                  </Button>
                ) : null}
                <Button type="button" onClick={() => void handleDismiss(item)}>
                  Dismiss
                </Button>
              </div>
            </div>
          </li>
        ))}
      </ul>
    </div>
  );
}
