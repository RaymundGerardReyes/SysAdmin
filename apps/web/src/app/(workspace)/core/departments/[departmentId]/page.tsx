import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { AlertBanner } from '@/components/ui/alert-banner';
import { DepartmentDetailActions } from '@/features/core/departments/components/department-detail-actions';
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
      {error || !data ? (
        <>
          <h1 id="main-heading" tabIndex={-1}>
            Department {departmentId}
          </h1>
          <AlertBanner
            tone="warning"
            title={error?.summary ?? 'Department unavailable'}
            correlationId={error?.correlationId}
          >
            {error?.actionableGuidance ?? 'Verify the department UUID and backend connectivity.'}
          </AlertBanner>
        </>
      ) : (
        <DepartmentDetailActions initialDepartment={data} />
      )}
    </div>
  );
}
