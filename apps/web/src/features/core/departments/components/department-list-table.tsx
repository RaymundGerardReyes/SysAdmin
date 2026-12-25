'use client';

import Link from 'next/link';
import { useState } from 'react';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { DataTable } from '@/components/tables/data-table';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { clearDepartmentHead, type DepartmentDto } from '../api/departments.client';
import { AssignHeadModal } from './assign-head-modal';
import { DepartmentForm } from './department-form';

export interface DepartmentListTableProps {
  readonly initialDepartments: ReadonlyArray<DepartmentDto>;
}

export function DepartmentListTable({ initialDepartments }: DepartmentListTableProps) {
  const [departments, setDepartments] = useState<ReadonlyArray<DepartmentDto>>(initialDepartments);
  const [query, setQuery] = useState('');
  const [assignTarget, setAssignTarget] = useState<DepartmentDto | null>(null);
  const [clearingDeptId, setClearingDeptId] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const filtered = departments.filter(
    (d) =>
      !query.trim() ||
      d.name.toLowerCase().includes(query.toLowerCase()) ||
      d.businessId.toLowerCase().includes(query.toLowerCase())
  );

  const handleClearHead = async (dept: DepartmentDto) => {
    if (clearingDeptId) return;
    setApiError(null);
    setClearingDeptId(dept.id);

    try {
      const currentVersion = Number(dept.rowVersion ?? 1);
      const res = await clearDepartmentHead(dept.id, currentVersion);
      setDepartments((prev) =>
        prev.map((d) =>
          d.id === dept.id
            ? {
                ...d,
                headEmployeeId: null,
                headEmployeeName: null,
                rowVersion: Number(res.rowVersion ?? currentVersion)
              }
            : d
        )
      );
    } catch (err) {
      if (err instanceof ApiClientError) {
        setApiError(err.translated);
      } else {
        setApiError(
          translateProblemDetails(
            { detail: err instanceof Error ? err.message : 'Unexpected network error. Please retry.' },
            500
          )
        );
      }
    } finally {
      setClearingDeptId(null);
    }
  };

  return (
    <div>
      <details className="mb-4">
        <summary className="eq-btn eq-btn-primary mb-3">Add department</summary>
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
      </details>

      <UnderstandableErrorSummary error={apiError} />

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
            render: (d) => <Link href={`/core/departments?departmentId=${encodeURIComponent(d.id)}#selected-record`}>{d.businessId}</Link>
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
              <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                <Button
                  type="button"
                  aria-label={`Assign head for ${d.name}`}
                  disabled={clearingDeptId === d.id}
                  onClick={() => setAssignTarget(d)}
                >
                  Assign Head
                </Button>
                {d.headEmployeeId ? (
                  <Button
                    type="button"
                    aria-label={`Clear head for ${d.name}`}
                    disabled={clearingDeptId !== null}
                    onClick={() => handleClearHead(d)}
                  >
                    {clearingDeptId === d.id ? 'Clearing...' : 'Clear Head'}
                  </Button>
                ) : null}
              </div>
            )
          }
        ]}
      />

      <AssignHeadModal
        department={assignTarget}
        onClose={() => setAssignTarget(null)}
        onAssigned={(deptId, headId, newVer, headName) =>
          setDepartments((prev) =>
            prev.map((d) =>
              d.id === deptId
                ? {
                    ...d,
                    headEmployeeId: headId,
                    headEmployeeName: headName ?? d.headEmployeeName,
                    rowVersion: newVer
                  }
                : d
            )
          )
        }
      />
    </div>
  );
}
