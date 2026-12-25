import type { Node } from '@xyflow/react';

export type OrgLayoutDirection = 'TB' | 'LR';
export type OrgNodeKind = 'employee' | 'department';

export interface OrgChartRecord {
  readonly id: string;
  readonly entityId: string;
  readonly kind: OrgNodeKind;
  readonly businessId: string;
  readonly displayName: string;
  readonly subtitle: string;
  readonly departmentId: string;
  readonly departmentName: string;
  readonly status: string;
  readonly workEmail: string | null;
  readonly parentId: string | null;
  readonly isDepartmentHead: boolean;
  readonly headedDepartments: readonly string[];
}

export interface OrgNodeData extends Record<string, unknown> {
  readonly record: OrgChartRecord;
  readonly direction: OrgLayoutDirection;
  readonly directReportCount: number;
  readonly hiddenDescendantCount: number;
  readonly isCollapsed: boolean;
  readonly isSearchMatch: boolean;
  readonly isPathHighlighted: boolean;
  readonly onToggleCollapse: (nodeId: string) => void;
}

export type OrgFlowNode = Node<OrgNodeData, 'orgCard'>;

export interface OrgFilterState {
  readonly search: string;
  readonly departmentId: string;
  readonly includeInactive: boolean;
  readonly direction: OrgLayoutDirection;
}
