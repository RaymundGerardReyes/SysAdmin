import { WorkspaceDataError, WorkspacePanel, PageHeading } from '@/components/ui/workspace-panel';
import { NotificationTabs } from '@/features/notifications/alerts/components/notification-tabs';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { hasPermission } from '@/lib/auth/permission-guard';
import { resolveServerSession } from '@/lib/auth/session.server';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function DeliveryPage() {
  const session = await resolveServerSession();
  const chat = hasPermission(session, 'Integrations.GetGoogleChatConnectionStatus')
    ? await serverApiFetch<ApiSchema<'GoogleChatConnectionStatusDto'>>('/api/v1/integrations/google-chat/status')
    : null;
  return (
    <div>
      <PageHeading title="Notification center" tag="Workspace / Notifications & rules"
        description="Review where alerts appear and which channels are connected." />
      <NotificationTabs current="Delivery" showRules={hasPermission(session, 'Notifications.ListNotificationRules')} />
      <div className="eq-split">
        <WorkspacePanel title="In-app notifications">
          <p>Inbox entries show alerts addressed to your account. Marking an alert read updates your unread count.</p>
          <p className="text-text-muted">Read status applies to the inbox only. External delivery receipts are unavailable here.</p>
        </WorkspacePanel>
        {chat && <WorkspacePanel title="Google Chat">
          <WorkspaceDataError error={chat.error} />
          {chat.data && <p>{!chat.data.isEnabled ? 'Google Chat is disabled for this workspace.' :
            chat.data.isConnected ? 'Connected · ' + chat.data.googleEmail : 'Open the Chat widget to connect your account.'}</p>}
        </WorkspacePanel>}
      </div>
    </div>
  );
}
