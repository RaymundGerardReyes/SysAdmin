import { serverApiFetch } from '@/lib/api/server-fetch';
import { DepartmentListTable } from '@/features/core/departments/components/department-list-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function DepartmentsPage() {
  const { data } = await serverApiFetch<ApiSchema<'CursorPageOfDepartmentDto'>>(
    '/api/v1/core/departments'
  );

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Departments Master Registry
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1.25rem' }}>
        Maintain canonical organizational units and active department leadership assignments.
      </p>
      <DepartmentListTable initialDepartments={data?.items ?? []} />
    </div>
  );
}
