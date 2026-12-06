import { describe, expect, it } from 'vitest';
import type { DepartmentDto } from '@/features/core/departments/api/departments.client';
import type { EmployeeListItemDto } from '@/features/core/employees/api/employees.client';
import { buildOrgHierarchy } from '@/features/core/org-chart/lib/org-graph-builder';
import { buildDagreOrgLayout } from '@/features/core/org-chart/lib/org-dagre-layout';

const DEPARTMENTS: DepartmentDto[] = [
  {
    id: 'dept-exec',
    businessId: 'DEPT-001',
    name: 'Executive',
    description: null,
    status: 'Active',
    parentDepartmentId: null,
    headEmployeeId: 'emp-ceo',
    headEmployeeName: 'John Anderson',
    rowVersion: 1
  },
  {
    id: 'dept-it',
    businessId: 'DEPT-002',
    name: 'Information Technology',
    description: null,
    status: 'Active',
    parentDepartmentId: 'dept-exec',
    headEmployeeId: 'emp-it-mgr',
    headEmployeeName: 'Michael Smith',
    rowVersion: 1
  },
  {
    id: 'dept-ops',
    businessId: 'DEPT-003',
    name: 'Operations',
    description: null,
    status: 'Active',
    parentDepartmentId: 'dept-exec',
    headEmployeeId: null,
    headEmployeeName: null,
    rowVersion: 1
  }
];

const EMPLOYEES: EmployeeListItemDto[] = [
  {
    id: 'emp-ceo',
    businessId: 'EMP-001',
    derivedFullName: 'John Anderson',
    workEmail: 'john@eduquest.test',
    departmentId: 'dept-exec',
    departmentName: 'Executive',
    jobTitle: 'CEO',
    status: 'Active',
    duplicateReviewStatus: 'Clean',
    rowVersion: 1
  },
  {
    id: 'emp-it-mgr',
    businessId: 'EMP-002',
    derivedFullName: 'Michael Smith',
    workEmail: 'michael@eduquest.test',
    departmentId: 'dept-it',
    departmentName: 'Information Technology',
    jobTitle: 'IT Manager',
    status: 'Active',
    duplicateReviewStatus: 'Clean',
    rowVersion: 1
  },
  {
    id: 'emp-dev',
    businessId: 'EMP-003',
    derivedFullName: 'David Brown',
    workEmail: 'david@eduquest.test',
    departmentId: 'dept-it',
    departmentName: 'Information Technology',
    jobTitle: 'Software Engineer',
    status: 'Active',
    duplicateReviewStatus: 'Clean',
    rowVersion: 1
  },
  {
    id: 'emp-ops-1',
    businessId: 'EMP-004',
    derivedFullName: 'Elena Cruz',
    workEmail: 'elena@eduquest.test',
    departmentId: 'dept-ops',
    departmentName: 'Operations',
    jobTitle: 'Operations Specialist',
    status: 'Active',
    duplicateReviewStatus: 'Clean',
    rowVersion: 1
  },
  {
    id: 'emp-former',
    businessId: 'EMP-005',
    derivedFullName: 'Former Staff',
    workEmail: 'former@eduquest.test',
    departmentId: 'dept-it',
    departmentName: 'Information Technology',
    jobTitle: 'Contractor',
    status: 'Resigned',
    duplicateReviewStatus: 'Clean',
    rowVersion: 1
  }
];

describe('Org Chart Graph Builder & Dagre Layout', () => {
  it('derives manager edges from department heads, creates unheaded unit fallback, and filters inactive by default', () => {
    const res = buildOrgHierarchy(DEPARTMENTS, EMPLOYEES, {
      includeInactive: false,
      departmentId: '',
      search: '',
      collapsedIds: new Set()
    });

    const byId = new Map(res.visibleRecords.map((r) => [r.id, r]));
    expect(byId.has('emp-former')).toBe(false);
    expect(byId.get('emp-ceo')?.parentId).toBeNull();
    expect(byId.get('emp-it-mgr')?.parentId).toBe('emp-ceo');
    expect(byId.get('emp-dev')?.parentId).toBe('emp-it-mgr');
    expect(byId.get('dept:dept-ops')?.parentId).toBe('emp-ceo');
    expect(byId.get('emp-ops-1')?.parentId).toBe('dept:dept-ops');

    const layout = buildDagreOrgLayout({
      visibleRecords: res.visibleRecords,
      direction: 'TB',
      selectedNodeId: 'emp-dev',
      directReportCounts: res.directReportCounts,
      totalDescendantCounts: res.totalDescendantCounts,
      collapsedIds: new Set(),
      searchMatchIds: res.searchMatchIds,
      onToggleCollapse: () => {}
    });

    const ceoNode = layout.nodes.find((n) => n.id === 'emp-ceo')!;
    const devNode = layout.nodes.find((n) => n.id === 'emp-dev')!;
    expect(devNode.position.y).toBeGreaterThan(ceoNode.position.y);
    expect(layout.edges.some((e) => e.source === 'emp-it-mgr' && e.target === 'emp-dev' && e.animated)).toBe(true);
  });

  it('hides descendants on branch collapse and preserves ancestor path on department filter', () => {
    const collapsed = buildOrgHierarchy(DEPARTMENTS, EMPLOYEES, {
      includeInactive: false,
      departmentId: '',
      search: '',
      collapsedIds: new Set(['emp-it-mgr'])
    });
    expect(collapsed.visibleRecords.some((r) => r.id === 'emp-dev')).toBe(false);
    expect(collapsed.totalDescendantCounts.get('emp-it-mgr')).toBe(1);

    const deptFiltered = buildOrgHierarchy(DEPARTMENTS, EMPLOYEES, {
      includeInactive: false,
      departmentId: 'dept-it',
      search: '',
      collapsedIds: new Set()
    });
    const ids = new Set(deptFiltered.visibleRecords.map((r) => r.id));
    expect(ids.has('emp-ceo')).toBe(true);
    expect(ids.has('emp-it-mgr')).toBe(true);
    expect(ids.has('emp-dev')).toBe(true);
    expect(ids.has('emp-ops-1')).toBe(false);
  });
});
