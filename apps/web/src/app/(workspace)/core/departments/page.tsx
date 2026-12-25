import Link from 'next/link';
import { WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { DepartmentListTable } from '@/features/core/departments/components/department-list-table';
import { DepartmentDetailActions } from '@/features/core/departments/components/department-detail-actions';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function DepartmentListPage({
  searchParams
}: {
  readonly searchParams: Promise<{ departmentId?: string | string[] }>;
}) {
  const { departmentId } = await searchParams;
  const selectedId = typeof departmentId === 'string' && departmentId ? encodeURIComponent(departmentId) : null;
  const [list, selected] = await Promise.all([
    serverApiFetch<ApiSchema<'CursorPageOfDepartmentDto'>>('/api/v1/core/departments'),
    selectedId ? serverApiFetch<ApiSchema<'DepartmentDto'>>('/api/v1/core/departments/' + selectedId) : null
  ]);

  return (
    <div>
      <header>
        <h1 id="main-heading" tabIndex={-1}>Departments</h1>
        <p className="mt-2 text-sm text-text-muted">Maintain department records, department heads, and employee relationships.</p>
      </header>
      <WorkspaceDataError error={list.error} />
      <div className={selectedId ? 'eq-detail-split' : undefined}>
        {list.data ? <DepartmentListTable initialDepartments={list.data.items} /> : <div />}
        {selectedId ? (
          <section className="eq-panel flex flex-col gap-3" aria-label="Selected department" id="selected-record">
            <div className="flex flex-wrap gap-4 text-sm font-semibold text-brand-accent">
              <Link href="/core/departments">Close details</Link>
              {selected?.data ? <Link href={'/core/departments/' + selectedId}>Open full record</Link> : null}
            </div>
            <WorkspaceDataError error={selected?.error ?? null} />
            {selected?.data ? <DepartmentDetailActions key={selectedId} initialDepartment={selected.data} embedded /> : null}
          </section>
        ) : null}
      </div>
    </div>
  );
}
