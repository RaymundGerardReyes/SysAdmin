'use client';

import Link from 'next/link';
import { useState } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
import { Badge } from '@/components/ui/badge';
import type { EmployeeListItemDto } from '../api/employees.client';
import { EmployeeEditForm } from './employee-edit-form';

export interface EmployeeListTableProps {
  readonly initialEmployees: ReadonlyArray<EmployeeListItemDto>;
}

export function EmployeeListTable({ initialEmployees }: EmployeeListTableProps) {
  const [employees, setEmployees] = useState<ReadonlyArray<EmployeeListItemDto>>(initialEmployees);
  const [query, setQuery] = useState('');

  const filtered = employees.filter(
    (e) =>
      !query.trim() ||
      e.derivedFullName.toLowerCase().includes(query.toLowerCase()) ||
      e.workEmail.toLowerCase().includes(query.toLowerCase()) ||
      e.businessId.toLowerCase().includes(query.toLowerCase())
  );

  return (
    <div>
      <EmployeeEditForm
        onCreated={(created) =>
          setEmployees((prev) => [
            {
              id: created.id,
              businessId: created.businessId,
              derivedFullName: created.derivedFullName,
              workEmail: 'pending-refresh@eduquest.internal',
              departmentId: '',
              departmentName: 'Assigned Department',
              jobTitle: 'New Hire',
              status: 'Active',
              duplicateReviewStatus: created.duplicateReviewStatus,
              rowVersion: created.rowVersion
            },
            ...prev
          ])
        }
      />

      <FilterToolbar
        searchLabel="Search Employees by Name, ID, or Email"
        query={query}
        onQueryChange={setQuery}
        onReset={() => setQuery('')}
      />

      <DataTable
        caption="Employee Master Directory"
        rows={filtered}
        getRowKey={(e) => e.id}
        columns={[
          {
            key: 'name',
            header: 'Employee',
            isRowHeader: true,
            render: (e) => (
              <Link href={`/core/employees/${encodeURIComponent(e.id)}`}>{e.derivedFullName}</Link>
            )
          },
          { key: 'businessId', header: 'ID', render: (e) => <code>{e.businessId}</code> },
          { key: 'email', header: 'Work Email', render: (e) => e.workEmail },
          { key: 'dept', header: 'Department', render: (e) => e.departmentName },
          {
            key: 'status',
            header: 'Standing',
            render: (e) => (
              <Badge variant={e.status === 'Active' ? 'success' : 'warning'}>{e.status}</Badge>
            )
          }
        ]}
      />
    </div>
  );
}
