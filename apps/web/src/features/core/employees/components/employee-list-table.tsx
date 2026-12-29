'use client';

import Link from 'next/link';
import { useCallback, useEffect, useMemo, useState } from 'react';
import { Dialog } from '@/components/ui/dialog';
import { RegisterHeader } from '@/components/ui/register-header';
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
  const [creating, setCreating] = useState(false);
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
      e.derivedFullName.toLowerCase().includes(query.trim().toLowerCase()) ||
      e.workEmail.toLowerCase().includes(query.trim().toLowerCase()) ||
      e.businessId.toLowerCase().includes(query.trim().toLowerCase()))
  );

  return (
    <div className="eq-panel eq-register">
      <RegisterHeader title="Employee directory" count={filtered.length} action="Add employee" onClick={() => setCreating(true)} />
      <FilterToolbar
        searchLabel="Search Employees by Name, ID, or Email"
        query={query}
        onQueryChange={setQuery}
        onReset={() => { setQuery(''); setDepartment(''); }}
        extraControls={<label className="grid gap-1 text-sm">
          Department
          <select className="eq-select" value={department} onChange={(event) => setDepartment(event.target.value)}>
            <option value="">All departments</option>
            {departments.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
          </select>
        </label>}
      />

      <DataTable
        caption="Employee directory"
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
          { key: 'businessId', secondary: true, header: 'ID', render: (e) => <code>{e.businessId}</code> },
          { key: 'email', secondary: true, header: 'Work Email', render: (e) => e.workEmail },
          { key: 'job', header: 'Job title', secondary: true, render: (e) => e.jobTitle },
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

      {creating && <Dialog open title="Add employee" onClose={() => setCreating(false)}>
        <EmployeeEditForm
          departmentOptions={departmentOptions}
          onCreated={(created, values) => {
            setEmployees((prev) => [{
              ...created,
              workEmail: values.workEmail.trim(),
              departmentId: values.departmentId,
              departmentName: departments.find((d) => d.id === values.departmentId)?.name ?? '—',
              jobTitle: values.jobTitle.trim(),
              status: 'Active'
            }, ...prev]);
            setQuery('');
            setDepartment('');
            setCreating(false);
          }}
        />
        <button className="eq-btn mt-3" onClick={() => setCreating(false)}>Cancel</button>
      </Dialog>}
    </div>
  );
}
