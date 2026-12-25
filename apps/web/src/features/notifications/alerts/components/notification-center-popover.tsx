'use client';

import Link from 'next/link';
import Image from 'next/image';
import bell from '@/assets/workspace/Bell1.svg';
import { useCallback, useEffect, useId, useState } from 'react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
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
  const [items, setItems] = useState<ReadonlyArray<NotificationItemDto>>([]);
  const [markingAll, setMarkingAll] = useState(false);
  const [isVisible, setIsVisible] = useState(
    typeof document === 'undefined' ? true : document.visibilityState !== 'hidden'
  );

  const refreshInbox = useCallback(async () => {
    try {
      const res = await listUserNotifications(true);
      setItems(res.page.items);
      setUnreadCount(Number(res.unreadCount ?? res.page.items.length));
    } catch {
      // Non-blocking background poll
    }
  }, []);

  useEffect(() => {
    const onVisibilityChange = () => {
      const nextVisible = document.visibilityState !== 'hidden';
      setIsVisible(nextVisible);
      if (nextVisible) {
        void refreshInbox();
      }
    };
    document.addEventListener('visibilitychange', onVisibilityChange);
    return () => document.removeEventListener('visibilitychange', onVisibilityChange);
  }, [refreshInbox]);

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
    try {
      await markAllNotificationsRead();
      setItems([]);
      setUnreadCount(0);
    } finally {
      setMarkingAll(false);
    }
  };

  return (
    <div style={{ display: 'inline-block', position: 'relative' }}>
      <Button
        type="button"
        aria-label={compact ? 'Alerts' : undefined}
        onClick={() => void refreshInbox()}
        {...({ popoverTarget: popoverId } as Record<string, string>)}
      >
        {compact ? <Image src={bell} width={18} height={18} unoptimized alt="" /> : 'Alerts'} <Badge tone={unreadCount > 0 ? 'warning' : 'neutral'}>{unreadCount}</Badge>
      </Button>

      <section
        id={popoverId}
        aria-label="Recent Operational Notifications"
        {...({ popover: 'auto' } as Record<string, string>)}
        style={{
          inlineSize: 'min(26rem, 92vw)',
          maxBlockSize: '28rem',
          overflow: 'auto'
        }}
      >
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.5rem', marginBlockEnd: '0.75rem' }}>
          <strong>Unread Alerts ({unreadCount})</strong>
          <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
            {unreadCount > 0 ? (
              <Button type="button" disabled={markingAll} onClick={() => void handleMarkAllRead()}>
                {markingAll ? 'Marking...' : 'Mark All Read'}
              </Button>
            ) : null}
            <Link href="/notifications">View All</Link>
          </div>
        </div>
        <NotificationList
          initialItems={items}
          showMarkAllRead={false}
          onUnreadDelta={(delta) => setUnreadCount((c) => Math.max(0, c + delta))}
        />
      </section>
    </div>
  );
}
