import { serverApiFetch } from '@/lib/api/server-fetch';
import { AuditTrailTable } from '@/features/governance/audit/components/audit-trail-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function GovernanceAuditPage() {
  const { data } = await serverApiFetch<ApiSchema<'CursorPageOfAuditEventSummaryDto'>>(
    '/api/v1/governance/audit/events'
  );

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Transactional Audit Trail & Safe Restore
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1.25rem' }}>
        Append-only governance ledger with field-level diff inspection and non-destructive Safe Restore.
      </p>
      <AuditTrailTable
        initialItems={data?.items ?? []}
        initialNextCursor={data?.nextCursor ?? null}
        initialHasMore={data?.hasMore ?? false}
      />
    </div>
  );
}
