import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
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
      <PageHeading tag="People / Employee directory" title="Employees"
        description="Find a colleague, review their access or add an employee. Sign-in accounts are managed separately." />
      <WorkspaceDataError error={employeesRes.error} />
      {employeesRes.data ? <EmployeeListTable
        initialEmployees={employeesRes.data?.items ?? []}
        initialDepartments={departmentsRes.data?.items ?? []}
      /> : null}
    </div>
  );
}
