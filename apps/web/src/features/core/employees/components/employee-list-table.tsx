'use client';

import Link from 'next/link';
import { useCallback, useEffect, useMemo, useState } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
import { Badge } from '@/components/ui/badge';
import type { EntityComboboxOption } from '@/components/ui/entity-combobox';
import { listDepartments, type DepartmentDto } from '@/features/core/departments/api/departments.client';
import type { EmployeeListItemDto } from '../api/employees.client';
import { EmployeeEditForm } from './employee-edit-form';

export interface EmployeeListTableProps {
  readonly initialEmployees: ReadonlyArray<EmployeeListItemDto>;
  readonly initialDepartments?: ReadonlyArray<DepartmentDto>;
}

export function EmployeeListTable({
  initialEmployees,
  initialDepartments = []
}: EmployeeListTableProps) {
  const [employees, setEmployees] = useState<ReadonlyArray<EmployeeListItemDto>>(initialEmployees);
  const [departments, setDepartments] = useState<ReadonlyArray<DepartmentDto>>(initialDepartments);
  const [query, setQuery] = useState('');
  const [department, setDepartment] = useState('');

  const refreshDepartments = useCallback(async () => {
    try {
      const page = await listDepartments();
      if (page?.items) setDepartments(page.items);
    } catch {
      // Keep last known department options if transient refresh fails
    }
  }, []);

  useEffect(() => {
    void refreshDepartments();
    const handleFocus = () => {
      void refreshDepartments();
    };
    window.addEventListener('focus', handleFocus);
    return () => window.removeEventListener('focus', handleFocus);
  }, [refreshDepartments]);

  const departmentOptions = useMemo<ReadonlyArray<EntityComboboxOption>>(
    () =>
      departments.map((d) => ({
        value: d.id,
        label: d.name,
        code: d.businessId,
        badge: d.status,
        disabled: d.status !== 'Active',
        disabledReason: d.status !== 'Active' ? `Status: ${d.status}` : undefined
      })),
    [departments]
  );

  const filtered = employees.filter(
    (e) => (!department || e.departmentId === department) && (
      !query.trim() ||
      e.derivedFullName.toLowerCase().includes(query.toLowerCase()) ||
      e.workEmail.toLowerCase().includes(query.toLowerCase()) ||
      e.businessId.toLowerCase().includes(query.toLowerCase()))
  );

  return (
    <div className="eq-screen">
      <div className="flex justify-end"><a href="#add-employee" className="eq-btn eq-btn-primary no-underline">Add employee</a></div>
      <div className="eq-panel flex flex-wrap items-end gap-4">
      <FilterToolbar
        searchLabel="Search Employees by Name, ID, or Email"
        query={query}
        onQueryChange={setQuery}
        onReset={() => { setQuery(''); setDepartment(''); }}
      />

      <label className="grid gap-1 text-sm">
        Department
        <select className="eq-select" value={department} onChange={(event) => setDepartment(event.target.value)}>
          <option value="">All departments</option>
          {departments.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
        </select>
      </label>
      </div>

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

      <div className="eq-panel" id="add-employee">
        <EmployeeEditForm
          departmentOptions={departmentOptions.length > 0 ? departmentOptions : undefined}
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

      </div>
    </div>
  );
}
