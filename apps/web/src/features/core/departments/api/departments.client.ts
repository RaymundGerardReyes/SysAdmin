import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type DepartmentDto = ApiSchema<'DepartmentDto'>;
export type DepartmentCreatedDto = ApiSchema<'DepartmentCreatedDto'>;
export type DepartmentUpdatedDto = ApiSchema<'DepartmentUpdatedDto'>;
export type DepartmentHeadAssignedDto = ApiSchema<'DepartmentHeadAssignedDto'>;
export type DepartmentHeadClearedDto = ApiSchema<'DepartmentHeadClearedDto'>;
export type CreateDepartmentRequest = ApiSchema<'CreateDepartmentRequest'>;
export type UpdateDepartmentRequest = ApiSchema<'UpdateDepartmentRequest'>;
export type CursorPageOfDepartmentDto = ApiSchema<'CursorPageOfDepartmentDto'>;

export function listDepartments(cursor?: string) {
  const qs = cursor ? `?cursor=${encodeURIComponent(cursor)}` : '';
  return browserApiFetch<CursorPageOfDepartmentDto>(`/api/v1/core/departments${qs}`);
}

export function getDepartmentById(departmentId: string) {
  return browserApiFetch<DepartmentDto>(`/api/v1/core/departments/${encodeURIComponent(departmentId)}`);
}

export function createDepartment(payload: CreateDepartmentRequest) {
  return browserApiFetch<DepartmentCreatedDto>('/api/v1/core/departments', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'dept-create'
  });
}

export function updateDepartment(departmentId: string, payload: UpdateDepartmentRequest) {
  return browserApiFetch<DepartmentUpdatedDto>(
    `/api/v1/core/departments/${encodeURIComponent(departmentId)}`,
    {
      method: 'PUT',
      body: payload,
      idempotencyPrefix: 'dept-update'
    }
  );
}

export function assignDepartmentHead(
  departmentId: string,
  headEmployeeId: string,
  expectedRowVersion: number
) {
  return browserApiFetch<DepartmentHeadAssignedDto>(
    `/api/v1/core/departments/${encodeURIComponent(departmentId)}/head`,
    {
      method: 'POST',
      body: { headEmployeeId, expectedRowVersion },
      idempotencyPrefix: 'dept-head'
    }
  );
}

export function clearDepartmentHead(departmentId: string, expectedRowVersion: number) {
  return browserApiFetch<DepartmentHeadClearedDto>(
    `/api/v1/core/departments/${encodeURIComponent(departmentId)}/head?expectedRowVersion=${encodeURIComponent(String(expectedRowVersion))}`,
    {
      method: 'DELETE',
      idempotencyPrefix: 'dept-head-clear'
    }
  );
}
