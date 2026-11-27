import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { Badge } from '@/components/ui/badge';
import { AlertBanner } from '@/components/ui/alert-banner';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function DepartmentDetailPage({
  params
}: {
  readonly params: Promise<{ departmentId: string }>;
}) {
  const { departmentId } = await params;
  const { data, error } = await serverApiFetch<ApiSchema<'DepartmentDto'>>(
    `/api/v1/core/departments/${encodeURIComponent(departmentId)}`
  );

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href="/core/departments">Back to Departments</Link>
      </p>
      <h1 id="main-heading" tabIndex={-1}>
        {data ? `${data.name} (${data.businessId})` : `Department ${departmentId}`}
      </h1>
      {error ? (
        <AlertBanner tone="warning" title={error.summary} correlationId={error.correlationId}>
          {error.actionableGuidance}
        </AlertBanner>
      ) : null}
      {data ? (
        <dl
          style={{
            display: 'grid',
            gridTemplateColumns: 'repeat(auto-fit, minmax(14rem, 1fr))',
            gap: '1rem',
            background: 'var(--surface-card)',
            border: '1px solid var(--border-subtle)',
            borderRadius: '0.75rem',
            padding: '1.25rem'
          }}
        >
          <div>
            <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Status</dt>
            <dd style={{ margin: '0.25rem 0 0' }}>
              <Badge variant={data.status === 'Active' ? 'success' : 'neutral'}>{data.status}</Badge>
            </dd>
          </div>
          <div>
            <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Department Head</dt>
            <dd style={{ margin: '0.25rem 0 0', fontWeight: 600 }}>
              {data.headEmployeeName ?? 'Unassigned'}
            </dd>
          </div>
          <div>
            <dt style={{ color: 'var(--text-muted)', fontSize: '0.875rem' }}>Row Version</dt>
            <dd style={{ margin: '0.25rem 0 0' }}>
              <code>v{String(data.rowVersion)}</code>
            </dd>
          </div>
        </dl>
      ) : null}
    </div>
  );
}
