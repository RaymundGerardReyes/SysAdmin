'use client';

import type { DepartmentDto } from '@/features/core/departments/api/departments.client';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import type { OrgFilterState, OrgLayoutDirection } from '../types/org-chart.types';

interface OrgChartToolbarProps {
  readonly departments: readonly DepartmentDto[];
  readonly filters: OrgFilterState;
  readonly isLoading: boolean;
  readonly hasCollapsedBranches: boolean;
  readonly onChangeFilters: (patch: Partial<OrgFilterState>) => void;
  readonly onExpandAll: () => void;
  readonly onCollapseAll: () => void;
  readonly onFitView: () => void;
  readonly onRefresh: () => void;
}

export function OrgChartToolbar({
  departments,
  filters,
  isLoading,
  hasCollapsedBranches,
  onChangeFilters,
  onExpandAll,
  onCollapseAll,
  onFitView,
  onRefresh
}: OrgChartToolbarProps) {
  const deptOptions = [
    { value: '', label: 'All Departments' },
    ...departments
      .slice()
      .sort((a, b) => a.name.localeCompare(b.name))
      .map((d) => ({ value: d.id, label: d.name }))
  ];

  return (
    <div className="eq-org-toolbar" role="toolbar" aria-label="Organizational chart controls">
      <div className="eq-org-toolbar-group" style={{ flex: '1 1 22rem' }}>
        <label htmlFor="org-search-input" className="visually-hidden">
          Search employees or roles
        </label>
        <Input
          id="org-search-input"
          type="search"
          value={filters.search}
          onChange={(e) => onChangeFilters({ search: e.target.value })}
          placeholder="Search name, title, ID, or email..."
          style={{ minInlineSize: '14rem', flex: '1 1 14rem' }}
        />

        <label htmlFor="org-dept-filter" className="visually-hidden">
          Filter by department
        </label>
        <Select
          id="org-dept-filter"
          value={filters.departmentId}
          onChange={(e) => onChangeFilters({ departmentId: e.target.value })}
          options={deptOptions}
          style={{ minInlineSize: '12rem' }}
        />

        <label htmlFor="org-layout-dir" className="visually-hidden">
          Chart layout direction
        </label>
        <Select
          id="org-layout-dir"
          value={filters.direction}
          onChange={(e) => onChangeFilters({ direction: e.target.value as OrgLayoutDirection })}
          options={[
            { value: 'TB', label: 'Top-to-Bottom' },
            { value: 'LR', label: 'Left-to-Right' }
          ]}
        />

        <label style={{ display: 'inline-flex', alignItems: 'center', gap: '0.35rem', fontSize: '0.82rem', cursor: 'pointer' }}>
          <input
            type="checkbox"
            checked={filters.includeInactive}
            onChange={(e) => onChangeFilters({ includeInactive: e.target.checked })}
          />
          Include inactive
        </label>
      </div>

      <div className="eq-org-toolbar-group">
        <Button type="button" onClick={hasCollapsedBranches ? onExpandAll : onCollapseAll}>
          {hasCollapsedBranches ? 'Expand All' : 'Collapse Branches'}
        </Button>
        <Button type="button" onClick={onFitView}>
          Fit View
        </Button>
        <Button type="button" variant="primary" disabled={isLoading} onClick={onRefresh}>
          {isLoading ? 'Syncing...' : 'Refresh'}
        </Button>
      </div>
    </div>
  );
}
