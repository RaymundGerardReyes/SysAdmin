'use client';

import Link from 'next/link';
import Image from 'next/image';
import bell from '@/assets/workspace/Bell1.svg';
import { InboxContext } from '@/components/navigation/unread-count';
import { useContext, useCallback, useEffect, useId, useRef, useState } from 'react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Skeleton } from '@/components/ui/skeleton';
import {
  listUserNotifications,
  markAllNotificationsRead,
  type NotificationItemDto
} from '../../api/notifications.client';
import { NotificationList } from './notification-list';

export interface NotificationCenterPopoverProps {
  readonly compact?: boolean;
  readonly initialUnreadCount?: number;
  readonly pollIntervalMs?: number;
}

/**
 * Visibility-aware alert popover using native HTML `popover` (Rule 3) and
 * pausing background polling whenever `document.visibilityState === 'hidden'`.
 */
export function NotificationCenterPopover({
  compact = false,
  initialUnreadCount = 0,
  pollIntervalMs = 30_000
}: NotificationCenterPopoverProps) {
  const popoverId = useId().replace(/:/g, '');
  const [unreadCount, setUnreadCount] = useState(initialUnreadCount);
  const { update } = useContext(InboxContext);
  useEffect(() => { update(unreadCount); }, [unreadCount, update]);
  const [items, setItems] = useState<ReadonlyArray<NotificationItemDto>>([]);
  const [markingAll, setMarkingAll] = useState(false);
  const [markAllFailed, setMarkAllFailed] = useState(false);
  const [load, setLoad] = useState<'loading' | 'ready' | 'failed'>('loading');
  const panelRef = useRef<HTMLElement>(null);
  const closePanel = () => panelRef.current?.hidePopover?.();
  const [isVisible, setIsVisible] = useState(
    typeof document === 'undefined' ? true : document.visibilityState !== 'hidden'
  );

  const refreshInbox = useCallback(async () => {
    try {
      const res = await listUserNotifications(true);
      setItems(res.page.items);
      setUnreadCount(Number(res.unreadCount ?? res.page.items.length));
      setLoad('ready');
    } catch {
      // Keep the last good list on screen; only an inbox that never loaded shows the failure.
      setLoad((state) => (state === 'ready' ? state : 'failed'));
    }
  }, []);

  useEffect(() => {
    if (compact) void refreshInbox();
    const onVisibilityChange = () => {
      const nextVisible = document.visibilityState !== 'hidden';
      setIsVisible(nextVisible);
      if (nextVisible) {
        void refreshInbox();
      }
    };
    document.addEventListener('visibilitychange', onVisibilityChange);
    window.addEventListener('eq-inbox-change', refreshInbox);
    return () => {
      document.removeEventListener('visibilitychange', onVisibilityChange);
      window.removeEventListener('eq-inbox-change', refreshInbox);
    };
  }, [compact, refreshInbox]);

  useEffect(() => {
    if (!isVisible) return;
    const timer = window.setInterval(() => {
      if (document.visibilityState !== 'hidden') {
        void refreshInbox();
      }
    }, pollIntervalMs);
    return () => window.clearInterval(timer);
  }, [isVisible, pollIntervalMs, refreshInbox]);

  const handleMarkAllRead = async () => {
    if (markingAll || unreadCount === 0) return;
    setMarkingAll(true);
    setMarkAllFailed(false);
    try {
      await markAllNotificationsRead();
      setItems([]);
      setUnreadCount(0);
      window.dispatchEvent(new CustomEvent('eq-inbox-change', { detail: {} }));
    } catch {
      setMarkAllFailed(true);
    } finally {
      setMarkingAll(false);
    }
  };

  return (
    <div style={{ display: 'inline-block', position: 'relative' }}>
      <Button
        type="button"
        aria-label={compact ? `Alerts · ${unreadCount} unread` : undefined}
        onClick={() => void refreshInbox()}
        {...({ popoverTarget: popoverId } as Record<string, string>)}
      >
        {compact ? <Image src={bell} width={18} height={18} unoptimized alt="" /> : 'Alerts'} {(!compact || unreadCount > 0) && <Badge tone={unreadCount > 0 ? 'warning' : 'neutral'}>{unreadCount}</Badge>}
      </Button>

      <section
        id={popoverId}
        ref={panelRef}
        aria-label="Recent Operational Notifications"
        popover="auto"
        className="eq-popover eq-inbox"
      >
        <header className="eq-inbox-header">
          <h2 className="flex items-center gap-2 text-base font-semibold">
            Unread Alerts
            <Badge tone={unreadCount > 0 ? 'accent' : 'neutral'}>{unreadCount}</Badge>
          </h2>
          {unreadCount > 0 ? (
            <button type="button" className="eq-alert-action eq-alert-open" disabled={markingAll}
              onClick={() => void handleMarkAllRead()}>
              {markingAll ? 'Marking...' : 'Mark All Read'}
            </button>
          ) : null}
        </header>
        <div className="eq-inbox-body" tabIndex={0} role="region" aria-label="Unread alerts">
          {markAllFailed && (
            <p role="alert" className="eq-alert-error">Alerts could not be marked as read. Try again.</p>
          )}
          {load === 'loading' && (
            <div role="status" className="grid gap-3 py-3">
              <span className="sr-only">Loading alerts</span>
              {[0, 1, 2].map((row) => <Skeleton key={row} className="h-18 rounded-lg" />)}
            </div>
          )}
          {load === 'failed' && (
            <div role="alert" className="eq-alert-empty">
              <p className="text-text-muted">Alerts could not be loaded.</p>
              <Button type="button" onClick={() => void refreshInbox()}>Try again</Button>
            </div>
          )}
          {load === 'ready' && (
            <NotificationList
              grouped
              initialItems={items}
              showMarkAllRead={false}
              onNavigate={closePanel}
              onUnreadDelta={(delta) => setUnreadCount((c) => Math.max(0, c + delta))}
            />
          )}
        </div>
        <footer className="eq-inbox-footer">
          {load === 'ready' && unreadCount > items.length && (
            <span className="text-text-muted">Showing the latest {items.length} of {unreadCount}</span>
          )}
          <Link href="/notifications" className="eq-alert-action eq-alert-open ms-auto" onClick={closePanel}>
            View All
          </Link>
        </footer>
      </section>
    </div>
  );
}
