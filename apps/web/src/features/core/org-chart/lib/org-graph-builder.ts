import type { DepartmentDto } from '@/features/core/departments/api/departments.client';
import type { EmployeeListItemDto } from '@/features/core/employees/api/employees.client';
import type { OrgChartRecord } from '../types/org-chart.types';

const ACTIVE_EMPLOYEE_STATUSES = new Set(['Active', 'Probationary', 'OnLeave']);

export interface OrgHierarchyResult {
  readonly allRecords: readonly OrgChartRecord[];
  readonly visibleRecords: readonly OrgChartRecord[];
  readonly directReportCounts: ReadonlyMap<string, number>;
  readonly totalDescendantCounts: ReadonlyMap<string, number>;
  readonly searchMatchIds: ReadonlySet<string>;
}

export function isActiveEmployeeStatus(status: string): boolean {
  return ACTIVE_EMPLOYEE_STATUSES.has(status);
}

export function buildOrgHierarchy(
  departments: readonly DepartmentDto[],
  employees: readonly EmployeeListItemDto[],
  options: {
    readonly includeInactive: boolean;
    readonly departmentId: string;
    readonly search: string;
    readonly collapsedIds: ReadonlySet<string>;
  }
): OrgHierarchyResult {
  const deptById = new Map(departments.map((d) => [d.id, d]));
  const eligibleEmployees = options.includeInactive
    ? employees
    : employees.filter((e) => isActiveEmployeeStatus(e.status));
  const empById = new Map(eligibleEmployees.map((e) => [e.id, e]));

  const deptHeadNodeId = new Map<string, string>();
  const headedDeptNamesByEmp = new Map<string, string[]>();
  const primaryHeadedDeptByEmp = new Map<string, DepartmentDto>();

  for (const dept of departments) {
    if (dept.headEmployeeId && empById.has(dept.headEmployeeId)) {
      deptHeadNodeId.set(dept.id, dept.headEmployeeId);
      const list = headedDeptNamesByEmp.get(dept.headEmployeeId) ?? [];
      list.push(dept.name);
      headedDeptNamesByEmp.set(dept.headEmployeeId, list);
      if (!primaryHeadedDeptByEmp.has(dept.headEmployeeId)) {
        primaryHeadedDeptByEmp.set(dept.headEmployeeId, dept);
      }
    }
  }

  const deptsWithMembers = new Set(eligibleEmployees.map((e) => e.departmentId));
  const deptsWithChildren = new Set(
    departments.map((d) => d.parentDepartmentId).filter((id): id is string => Boolean(id))
  );

  for (const dept of departments) {
    if (!deptHeadNodeId.has(dept.id) && (deptsWithMembers.has(dept.id) || deptsWithChildren.has(dept.id))) {
      deptHeadNodeId.set(dept.id, `dept:${dept.id}`);
    }
  }

  const resolveAncestorAnchor = (startDeptId: string | null, excludeNodeId: string): string | null => {
    const visited = new Set<string>();
    let current = startDeptId;
    while (current && !visited.has(current)) {
      visited.add(current);
      const anchor = deptHeadNodeId.get(current);
      if (anchor && anchor !== excludeNodeId) {
        return anchor;
      }
      current = deptById.get(current)?.parentDepartmentId ?? null;
    }
    return null;
  };

  const rawRecords: OrgChartRecord[] = [];

  for (const dept of departments) {
    const unitId = `dept:${dept.id}`;
    if (deptHeadNodeId.get(dept.id) !== unitId) continue;
    rawRecords.push({
      id: unitId,
      entityId: dept.id,
      kind: 'department',
      businessId: dept.businessId,
      displayName: dept.name,
      subtitle: 'Department Unit (No Head Assigned)',
      departmentId: dept.id,
      departmentName: dept.name,
      status: dept.status,
      workEmail: null,
      parentId: resolveAncestorAnchor(dept.parentDepartmentId, unitId),
      isDepartmentHead: false,
      headedDepartments: []
    });
  }

  for (const emp of eligibleEmployees) {
    const headedNames = headedDeptNamesByEmp.get(emp.id) ?? [];
    const primaryDept = primaryHeadedDeptByEmp.get(emp.id) ?? deptById.get(emp.departmentId);
    const isHead = headedNames.length > 0;
    const deptAnchor = deptHeadNodeId.get(emp.departmentId) ?? null;
    const parentId =
      isHead
        ? resolveAncestorAnchor(primaryDept?.parentDepartmentId ?? null, emp.id)
        : deptAnchor && deptAnchor !== emp.id
          ? deptAnchor
          : resolveAncestorAnchor(primaryDept?.parentDepartmentId ?? null, emp.id);

    rawRecords.push({
      id: emp.id,
      entityId: emp.id,
      kind: 'employee',
      businessId: emp.businessId,
      displayName: emp.derivedFullName,
      subtitle: emp.jobTitle,
      departmentId: emp.departmentId,
      departmentName: emp.departmentName,
      status: emp.status,
      workEmail: emp.workEmail,
      parentId,
      isDepartmentHead: isHead,
      headedDepartments: headedNames
    });
  }

  const allRecords = sanitizeForest(rawRecords);
  const byId = new Map(allRecords.map((r) => [r.id, r]));
  const childrenMap = buildChildrenMap(allRecords);

  const directReportCounts = new Map<string, number>();
  const totalDescendantCounts = new Map<string, number>();
  for (const rec of allRecords) {
    directReportCounts.set(rec.id, (childrenMap.get(rec.id) ?? []).length);
    totalDescendantCounts.set(rec.id, countDescendants(rec.id, childrenMap));
  }

  const deptScopeIds = collectSubDepartmentIds(departments, options.departmentId);
  const query = options.search.trim().toLowerCase();
  const searchMatchIds = new Set<string>();
  const keptIds = new Set<string>();

  const addWithAncestors = (id: string) => {
    let cur: string | null = id;
    const seen = new Set<string>();
    while (cur && !seen.has(cur)) {
      seen.add(cur);
      keptIds.add(cur);
      cur = byId.get(cur)?.parentId ?? null;
    }
  };

  for (const rec of allRecords) {
    const matchesDept = !deptScopeIds || deptScopeIds.has(rec.departmentId);
    if (!matchesDept) continue;

    if (!query) {
      addWithAncestors(rec.id);
      continue;
    }

    const haystack = `${rec.displayName} ${rec.subtitle} ${rec.departmentName} ${rec.businessId} ${rec.workEmail ?? ''}`.toLowerCase();
    if (haystack.includes(query)) {
      searchMatchIds.add(rec.id);
      addWithAncestors(rec.id);
    }
  }

  const visibleRecords = allRecords.filter((rec) => {
    if (!keptIds.has(rec.id)) return false;
    let cur = rec.parentId;
    const seen = new Set<string>();
    while (cur && !seen.has(cur)) {
      seen.add(cur);
      if (options.collapsedIds.has(cur)) return false;
      cur = byId.get(cur)?.parentId ?? null;
    }
    return true;
  });

  return {
    allRecords,
    visibleRecords,
    directReportCounts,
    totalDescendantCounts,
    searchMatchIds
  };
}

function sanitizeForest(records: readonly OrgChartRecord[]): OrgChartRecord[] {
  const byId = new Map(records.map((r) => [r.id, r]));
  const parentOf = new Map<string, string | null>();
  for (const r of records) {
    parentOf.set(r.id, r.parentId && r.parentId !== r.id && byId.has(r.parentId) ? r.parentId : null);
  }

  for (const r of records) {
    const visited = new Set<string>([r.id]);
    let cur = parentOf.get(r.id) ?? null;
    while (cur) {
      if (visited.has(cur)) {
        parentOf.set(r.id, null);
        break;
      }
      visited.add(cur);
      cur = parentOf.get(cur) ?? null;
    }
  }

  return records.map((r) => ({ ...r, parentId: parentOf.get(r.id) ?? null }));
}

function buildChildrenMap(records: readonly OrgChartRecord[]): Map<string, string[]> {
  const map = new Map<string, string[]>();
  for (const r of records) {
    if (!r.parentId) continue;
    const list = map.get(r.parentId) ?? [];
    list.push(r.id);
    map.set(r.parentId, list);
  }
  return map;
}

function countDescendants(nodeId: string, childrenMap: ReadonlyMap<string, string[]>): number {
  const stack = [...(childrenMap.get(nodeId) ?? [])];
  const visited = new Set<string>();
  while (stack.length > 0) {
    const next = stack.pop()!;
    if (visited.has(next)) continue;
    visited.add(next);
    for (const child of childrenMap.get(next) ?? []) stack.push(child);
  }
  return visited.size;
}

function collectSubDepartmentIds(departments: readonly DepartmentDto[], rootDeptId: string): Set<string> | null {
  if (!rootDeptId) return null;
  const result = new Set<string>([rootDeptId]);
  let expanded = true;
  while (expanded) {
    expanded = false;
    for (const d of departments) {
      if (d.parentDepartmentId && result.has(d.parentDepartmentId) && !result.has(d.id)) {
        result.add(d.id);
        expanded = true;
      }
    }
  }
  return result;
}
