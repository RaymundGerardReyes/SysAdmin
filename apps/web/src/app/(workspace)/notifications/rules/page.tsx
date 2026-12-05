import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { EvaluateDueSweepButton } from '@/features/notifications/rules/components/evaluate-due-sweep-button';
import { NotificationRuleEditor } from '@/features/notifications/rules/components/notification-rule-editor';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function NotificationRulesPage() {
  const { data } = await serverApiFetch<ReadonlyArray<ApiSchema<'NotificationRuleDto'>>>(
    '/api/v1/notifications/rules'
  );

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href="/notifications">Back to Notification Center</Link>
      </p>
      <h1 id="main-heading" tabIndex={-1}>
        Notification Rules Registry
      </h1>
      <EvaluateDueSweepButton />
      <NotificationRuleEditor initialRules={data ?? []} />
    </div>
  );
}
