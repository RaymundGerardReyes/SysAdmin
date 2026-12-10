import { WorkspaceDataError, WorkspacePanel } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { resolveServerSession } from '@/lib/auth/session.server';
import { hasPermission } from '@/lib/auth/permission-guard';
import { NotificationTabs } from '@/features/notifications/alerts/components/notification-tabs';
import { EvaluateDueSweepButton } from '@/features/notifications/rules/components/evaluate-due-sweep-button';
import { NotificationRuleEditor } from '@/features/notifications/rules/components/notification-rule-editor';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function NotificationRulesPage() {
  const [session, { data, error }] = await Promise.all([
    resolveServerSession(),
    serverApiFetch<ReadonlyArray<ApiSchema<'NotificationRuleDto'>>>('/api/v1/notifications/rules')
  ]);
  return (
    <div>
      <h1 id="main-heading" tabIndex={-1}>Notification center</h1>
      <NotificationTabs current="Rules" showRules={hasPermission(session, 'Notifications.ListNotificationRules')} />
      <WorkspaceDataError error={error} />
      {data ? (
        <WorkspacePanel title="Rule register">
          {hasPermission(session, 'Notifications.EvaluateFutureDueNotifications') ? <EvaluateDueSweepButton /> : null}
          <NotificationRuleEditor initialRules={data} />
        </WorkspacePanel>
      ) : null}
    </div>
  );
}
