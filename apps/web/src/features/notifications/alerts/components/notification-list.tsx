'use client';

import { useEffect, useState } from 'react';
import { Button } from '@/components/ui/button';
import { Icon } from '@/components/ui/icon';
import { ApiClientError } from '@/lib/api/browser-client';
import {
  dismissNotification,
  markAllNotificationsRead,
  markNotificationRead,
  type NotificationItemDto
} from '../../api/notifications.client';
import { groupNotifications, needsAttention } from '../notification-presentation';
import { NotificationRow } from './notification-row';

export interface NotificationListProps {
  readonly initialUnreadCount?: number;
  readonly initialItems: ReadonlyArray<NotificationItemDto>;
  readonly onUnreadDelta?: (delta: number) => void;
  readonly showMarkAllRead?: boolean;
  /** Collapse repeated alerts and separate urgent ones; used where space is tight. */
  readonly grouped?: boolean;
  readonly onNavigate?: () => void;
}

interface InboxChange {
  readonly ids?: ReadonlyArray<string>;
  readonly dismissed?: boolean;
}

const announce = (detail: InboxChange) => window.dispatchEvent(new CustomEvent('eq-inbox-change', { detail }));

function describe(err: unknown): string {
  return err instanceof ApiClientError
    ? err.translated.summary
    : 'The alert could not be updated. Check your connection and try again.';
}

export function NotificationList({
  initialUnreadCount,
  initialItems,
  onUnreadDelta,
  showMarkAllRead = true,
  grouped = false,
  onNavigate
}: NotificationListProps) {
  const [items, setItems] = useState<ReadonlyArray<NotificationItemDto>>(initialItems);
  const [total, setTotal] = useState(initialUnreadCount);
  const [markingAll, setMarkingAll] = useState(false);
  const [busyIds, setBusyIds] = useState<ReadonlySet<string>>(new Set());
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    setItems(initialItems);
    setTotal(initialUnreadCount);
  }, [initialItems, initialUnreadCount]);

  useEffect(() => {
    const sync = (event: Event) => {
      const { ids, dismissed } = (event as CustomEvent<InboxChange>).detail;
      const hit = (item: NotificationItemDto) => !ids || ids.includes(item.id);
      const unread = items.filter((item) => hit(item) && !item.isRead).length;
      setTotal((old) => old === undefined ? old : !ids ? 0 : Math.max(0, old - unread));
      setItems((old) => dismissed ? old.filter((item) => !hit(item)) :
        old.map((item) => hit(item) && !item.isRead ?
          { ...item, isRead: true, rowVersion: Number(item.rowVersion) + 1 } : item));
    };
    window.addEventListener('eq-inbox-change', sync);
    return () => window.removeEventListener('eq-inbox-change', sync);
  }, [items]);

  const unreadItemsCount = items.filter((i) => !i.isRead).length;

  const handleRead = async (targets: ReadonlyArray<NotificationItemDto>) => {
    setError(null);
    setBusyIds(new Set(targets.map((item) => item.id)));
    const done: string[] = [];
    try {
      for (const item of targets) {
        await markNotificationRead(item.id, false, Number(item.rowVersion ?? 1));
        done.push(item.id);
      }
    } catch (err) {
      setError(describe(err));
    } finally {
      // Report what did succeed, even when a later alert in the group failed.
      if (done.length > 0) {
        onUnreadDelta?.(-done.length);
        announce({ ids: done });
      }
      setBusyIds(new Set());
    }
  };

  const handleDismiss = async (item: NotificationItemDto) => {
    setError(null);
    setBusyIds(new Set([item.id]));
    try {
      await dismissNotification(item.id, Number(item.rowVersion ?? 1));
      if (!item.isRead) onUnreadDelta?.(-1);
      announce({ ids: [item.id], dismissed: true });
    } catch (err) {
      setError(describe(err));
    } finally {
      setBusyIds(new Set());
    }
  };

  const handleMarkAll = async () => {
    if (markingAll || unreadItemsCount === 0) return;
    setMarkingAll(true);
    setError(null);
    try {
      await markAllNotificationsRead();
      onUnreadDelta?.(-unreadItemsCount);
      announce({});
    } catch (err) {
      setError(describe(err));
    } finally {
      setMarkingAll(false);
    }
  };

  if (items.length === 0) {
    return (
      <div className="eq-alert-empty">
        <span className="eq-alert-icon" data-tone="info"><Icon name="check" /></span>
        <p className="text-text-muted">No active operational alerts in your inbox.</p>
      </div>
    );
  }

  const groups = grouped
    ? groupNotifications(items)
    : items.map((item) => ({ key: item.id, latest: item, earlier: [] }));
  const sections = grouped
    ? [
        { title: 'Needs attention', groups: groups.filter((g) => needsAttention(g.latest)) },
        { title: 'Updates', groups: groups.filter((g) => !needsAttention(g.latest)) }
      ].filter((section) => section.groups.length > 0)
    : [{ title: null, groups }];
  const canMarkAll = showMarkAllRead && unreadItemsCount > 0;

  return (
    <div className="min-w-0">
      {error && <p role="alert" className="eq-alert-error">{error}</p>}
      {(total !== undefined || canMarkAll) && (
        <div className="mb-3 flex min-h-11 flex-wrap items-center justify-between gap-2">
          {total !== undefined ? <p role="status" className="text-text-muted">{total} unread</p> : <span />}
          {canMarkAll && (
            <Button type="button" disabled={markingAll} onClick={() => void handleMarkAll()}>
              {markingAll ? 'Marking All Read...' : 'Mark All Read'}
            </Button>
          )}
        </div>
      )}
      {sections.map((section) => (
        <div key={section.title ?? 'all'}>
          {section.title && <h3 className="eq-alert-section">{section.title}</h3>}
          <ul className="eq-alert-list">
            {section.groups.map((group) => (
              <NotificationRow key={group.key} group={group} busyIds={busyIds} onNavigate={onNavigate}
                onRead={(targets) => void handleRead(targets)} onDismiss={(item) => void handleDismiss(item)} />
            ))}
          </ul>
        </div>
      ))}
    </div>
  );
}
