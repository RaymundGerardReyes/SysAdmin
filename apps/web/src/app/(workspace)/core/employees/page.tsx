import { serverApiFetch } from '@/lib/api/server-fetch';
import { EmployeeListTable } from '@/features/core/employees/components/employee-list-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function EmployeesPage() {
  const [employeesRes, departmentsRes] = await Promise.all([
    serverApiFetch<ApiSchema<'CursorPageOfEmployeeListItemDto'>>('/api/v1/core/employees'),
    serverApiFetch<ApiSchema<'CursorPageOfDepartmentDto'>>('/api/v1/core/departments')
  ]);

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Employee Master & 360 Directory
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1.25rem' }}>
        Canonical HR master records with server-derived full names, duplicate detection, and offboarding hooks.
      </p>
      <EmployeeListTable
        initialEmployees={employeesRes.data?.items ?? []}
        initialDepartments={departmentsRes.data?.items ?? []}
      />
    </div>
  );
}
