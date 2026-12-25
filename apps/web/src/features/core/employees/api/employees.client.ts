import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type EmployeeListItemDto = ApiSchema<'EmployeeListItemDto'>;
export type Employee360ProfileDto = ApiSchema<'Employee360ProfileDto'>;
export type EmployeeCreatedDto = ApiSchema<'EmployeeCreatedDto'>;
export type CreateEmployeeRequest = ApiSchema<'CreateEmployeeRequest'>;
export type UpdateEmployeeProfileRequest = ApiSchema<'UpdateEmployeeProfileRequest'>;
export type EmployeeProfileUpdatedDto = ApiSchema<'EmployeeProfileUpdatedDto'>;
export type CursorPageOfEmployeeListItemDto = ApiSchema<'CursorPageOfEmployeeListItemDto'>;

export interface ListEmployeesParams {
  readonly cursor?: string;
  readonly search?: string;
  readonly limit?: number;
  readonly status?: string;
}

export function listEmployees(cursorOrParams?: string | ListEmployeesParams) {
  const params: ListEmployeesParams =
    typeof cursorOrParams === 'string' ? { cursor: cursorOrParams } : (cursorOrParams ?? {});
  const qs = new URLSearchParams();
  if (params.cursor) qs.set('cursor', params.cursor);
  if (params.search) qs.set('search', params.search);
  if (params.limit) qs.set('limit', String(params.limit));
  if (params.status) qs.set('status', params.status);
  const queryString = qs.toString();
  return browserApiFetch<CursorPageOfEmployeeListItemDto>(
    `/api/v1/core/employees${queryString ? `?${queryString}` : ''}`
  );
}

export function getEmployee360Profile(employeeId: string) {
  return browserApiFetch<Employee360ProfileDto>(
    `/api/v1/core/employees/${encodeURIComponent(employeeId)}/360`
  );
}

export function createEmployee(payload: CreateEmployeeRequest) {
  return browserApiFetch<EmployeeCreatedDto>('/api/v1/core/employees', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'emp-create'
  });
}

export function updateEmployeeProfile(employeeId: string, payload: UpdateEmployeeProfileRequest) {
  return browserApiFetch<EmployeeProfileUpdatedDto>(
    `/api/v1/core/employees/${encodeURIComponent(employeeId)}`,
    {
      method: 'PUT',
      body: payload,
      idempotencyPrefix: 'emp-profile'
    }
  );
}

export function updateEmployeeStatus(
  employeeId: string,
  payload: ApiSchema<'UpdateEmployeeStatusRequest'>
) {
  return browserApiFetch<ApiSchema<'EmployeeStatusUpdatedDto'>>(
    `/api/v1/core/employees/${encodeURIComponent(employeeId)}/status`,
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'emp-status'
    }
  );
}

export function updateEmployeeDepartment(
  employeeId: string,
  payload: ApiSchema<'UpdateEmployeeDepartmentRequest'>
) {
  return browserApiFetch<ApiSchema<'EmployeeDepartmentUpdatedDto'>>(
    `/api/v1/core/employees/${encodeURIComponent(employeeId)}/department`,
    {
      method: 'PUT',
      body: payload,
      idempotencyPrefix: 'emp-dept'
    }
  );
}

export function resolveDuplicatePerson(
  employeeId: string,
  payload: ApiSchema<'ResolveDuplicatePersonRequest'>
) {
  return browserApiFetch<ApiSchema<'DuplicatePersonResolvedDto'>>(
    `/api/v1/core/employees/${encodeURIComponent(employeeId)}/resolve-duplicate`,
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'emp-dup-resolve'
    }
  );
}
