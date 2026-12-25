import { listDepartments, type DepartmentDto } from '@/features/core/departments/api/departments.client';
import { listEmployees, type EmployeeListItemDto } from '@/features/core/employees/api/employees.client';

const MAX_CURSOR_PAGES = 40;

export interface OrganizationSnapshot {
  readonly departments: readonly DepartmentDto[];
  readonly employees: readonly EmployeeListItemDto[];
  readonly isTruncated: boolean;
}

async function fetchAllCursorPages<T extends { readonly id: string }>(
  fetchPage: (cursor?: string) => Promise<{
    readonly items: ReadonlyArray<T>;
    readonly nextCursor: string | null;
    readonly hasMore: boolean;
  }>
): Promise<{ items: T[]; truncated: boolean }> {
  const byId = new Map<string, T>();
  let cursor: string | undefined;
  let truncated = false;

  for (let page = 0; page < MAX_CURSOR_PAGES; page += 1) {
    const res = await fetchPage(cursor);
    for (const item of res.items) {
      byId.set(item.id, item);
    }
    if (!res.hasMore || !res.nextCursor) {
      break;
    }
    cursor = res.nextCursor;
    if (page === MAX_CURSOR_PAGES - 1) {
      truncated = true;
    }
  }

  return { items: Array.from(byId.values()), truncated };
}

export async function fetchOrganizationSnapshot(): Promise<OrganizationSnapshot> {
  const [deptResult, empResult] = await Promise.all([
    fetchAllCursorPages((cursor) => listDepartments(cursor)),
    fetchAllCursorPages((cursor) => listEmployees({ cursor }))
  ]);

  return {
    departments: deptResult.items,
    employees: empResult.items,
    isTruncated: deptResult.truncated || empResult.truncated
  };
}
