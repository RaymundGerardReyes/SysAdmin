import { PageHeading, WorkspaceDataError, WorkspacePanel } from '@/components/ui/workspace-panel';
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
      <PageHeading tag="Workspace / Notifications & rules" title="Notification center"
        description="Review alerts and open the related record to see its current status." />
      <NotificationTabs current="Inbox" showRules={hasPermission(session, 'Notifications.ListNotificationRules')} />
      <WorkspaceDataError error={error} />
      {data ? (
        <WorkspacePanel title="Inbox">
          <NotificationList initialUnreadCount={Number(data.unreadCount)} initialItems={data.page.items} />
        </WorkspacePanel>
      ) : null}
    </div>
  );
}
