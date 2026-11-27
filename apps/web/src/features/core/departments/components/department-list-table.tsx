'use client';

import Link from 'next/link';
import { useState } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import type { DepartmentDto } from '../api/departments.client';
import { AssignHeadModal } from './assign-head-modal';
import { DepartmentForm } from './department-form';

export interface DepartmentListTableProps {
  readonly initialDepartments: ReadonlyArray<DepartmentDto>;
}

export function DepartmentListTable({ initialDepartments }: DepartmentListTableProps) {
  const [departments, setDepartments] = useState<ReadonlyArray<DepartmentDto>>(initialDepartments);
  const [query, setQuery] = useState('');
  const [assignTarget, setAssignTarget] = useState<DepartmentDto | null>(null);

  const filtered = departments.filter(
    (d) =>
      !query.trim() ||
      d.name.toLowerCase().includes(query.toLowerCase()) ||
      d.businessId.toLowerCase().includes(query.toLowerCase())
  );

  return (
    <div>
      <DepartmentForm
        onCreated={(created) =>
          setDepartments((prev) => [
            {
              id: created.id,
              businessId: created.businessId,
              name: created.name,
              description: null,
              status: 'Active',
              parentDepartmentId: null,
              headEmployeeId: null,
              headEmployeeName: null,
              rowVersion: created.rowVersion
            },
            ...prev
          ])
        }
      />

      <FilterToolbar
        searchLabel="Search Departments"
        query={query}
        onQueryChange={setQuery}
        onReset={() => setQuery('')}
      />

      <DataTable
        caption="Canonical Organizational Departments"
        rows={filtered}
        getRowKey={(d) => d.id}
        columns={[
          {
            key: 'businessId',
            header: 'Department ID',
            isRowHeader: true,
            render: (d) => <Link href={`/core/departments/${encodeURIComponent(d.id)}`}>{d.businessId}</Link>
          },
          { key: 'name', header: 'Name', render: (d) => d.name },
          {
            key: 'status',
            header: 'Status',
            render: (d) => (
              <Badge variant={d.status === 'Active' ? 'success' : 'neutral'}>{d.status}</Badge>
            )
          },
          { key: 'head', header: 'Department Head', render: (d) => d.headEmployeeName ?? 'Unassigned' },
          {
            key: 'actions',
            header: 'Governance',
            render: (d) => (
              <Button
                type="button"
                aria-label={`Assign head for ${d.name}`}
                onClick={() => setAssignTarget(d)}
              >
                Assign Head
              </Button>
            )
          }
        ]}
      />

      <AssignHeadModal
        department={assignTarget}
        onClose={() => setAssignTarget(null)}
        onAssigned={(deptId, headId, newVer) =>
          setDepartments((prev) =>
            prev.map((d) =>
              d.id === deptId ? { ...d, headEmployeeId: headId, rowVersion: newVer } : d
            )
          )
        }
      />
    </div>
  );
}
