import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { OutboxDlqTable } from '@/features/governance/outbox/components/outbox-dlq-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function GovernanceOutboxPage() {
  const { data } = await serverApiFetch<ReadonlyArray<ApiSchema<'DeadLetterOutboxItemDto'>>>(
    '/api/v1/governance/outbox/dead-letters?limit=50'
  );

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBlockEnd: '1.25rem' }}>
        <div>
          <h1 id="main-heading" tabIndex={-1} style={{ margin: 0 }}>
            Failed background tasks
          </h1>
          <p style={{ margin: '0.25rem 0 0', color: 'var(--text-muted)' }}>
            Work EduQuest could not finish on its own, such as sending a message. Check the reason, then try it again.
          </p>
        </div>
        <Link href="/governance/audit" className="eq-btn" style={{ textDecoration: 'none' }}>
          Back to change history
        </Link>
      </div>
      <OutboxDlqTable initialItems={data ?? []} />
    </div>
  );
}
