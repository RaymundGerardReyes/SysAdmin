import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { NotificationList } from '@/features/notifications/alerts/components/notification-list';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function NotificationsPage() {
  const { data } = await serverApiFetch<ApiSchema<'NotificationInboxPageDto'>>(
    '/api/v1/notifications'
  );

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBlockEnd: '1.25rem' }}>
        <div>
          <h1 id="main-heading" tabIndex={-1} style={{ margin: 0 }}>
            Operational Notification Center
          </h1>
          <p style={{ margin: '0.25rem 0 0', color: 'var(--text-muted)' }}>
            Deduplicated Outbox and future-due billing alerts ({String(data?.unreadCount ?? 0)} unread).
          </p>
        </div>
        <Link href="/notifications/rules" className="eq-btn" style={{ textDecoration: 'none' }}>
          Configure Alert Rules
        </Link>
      </div>
      <NotificationList initialItems={data?.page.items ?? []} />
    </div>
  );
}
