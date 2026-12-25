import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { QualityExceptionQueue } from '@/features/migration/quality/components/quality-exception-queue';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function MigrationQualityExceptionsPage() {
  const { data } = await serverApiFetch<ApiSchema<'CursorPageOfDataQualityExceptionDto'>>(
    '/api/v1/migration/quality-exceptions'
  );

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href="/migration">Back to Migration Control Plane</Link>
      </p>
      <h1 id="main-heading" tabIndex={-1}>
        Data Quality Exception Queue
      </h1>
      <QualityExceptionQueue initialExceptions={data?.items ?? []} />
    </div>
  );
}
