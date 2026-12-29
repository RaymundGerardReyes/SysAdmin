import Link from 'next/link';
import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { QualityExceptionQueue } from '@/features/migration/quality/components/quality-exception-queue';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function MigrationQualityExceptionsPage() {
  const { data, error } = await serverApiFetch<ApiSchema<'CursorPageOfDataQualityExceptionDto'>>(
    '/api/v1/migration/quality-exceptions?limit=100'
  );

  return (
    <div>
      <PageHeading tag="Migration & release" title="Data Quality Exception Queue"
        description="Record a decision for each held row. Blocking rows stop a rehearsal from passing.">
        <Link href="/migration" className="eq-btn no-underline">Back to Migration</Link>
      </PageHeading>
      <WorkspaceDataError error={error} />
      {data ? <QualityExceptionQueue initialExceptions={data.items} /> : null}
      {data?.hasMore ? <p role="status">Showing the first {data.items.length} exceptions, blocking rows first.</p> : null}
    </div>
  );
}
