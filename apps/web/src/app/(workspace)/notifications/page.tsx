import { WorkspaceDataError, WorkspacePanel } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { resolveServerSession } from '@/lib/auth/session.server';
import { hasPermission } from '@/lib/auth/permission-guard';
import { NotificationList } from '@/features/notifications/alerts/components/notification-list';
import { NotificationTabs } from '@/features/notifications/alerts/components/notification-tabs';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function NotificationsPage() {
  const [session, { data, error }] = await Promise.all([
    resolveServerSession(),
    serverApiFetch<ApiSchema<'NotificationInboxPageDto'>>('/api/v1/notifications')
  ]);
  return (
    <div>
      <h1 id="main-heading" tabIndex={-1}>Notification center</h1>
      <NotificationTabs current="Inbox" showRules={hasPermission(session, 'Notifications.ListNotificationRules')} />
      <WorkspaceDataError error={error} />
      {data ? (
        <WorkspacePanel title="Inbox">
          <p className="text-sm text-text-muted">{String(data.unreadCount)} unread</p>
          <NotificationList initialItems={data.page.items} />
        </WorkspacePanel>
      ) : null}
    </div>
  );
}
