import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type ServiceEmployeeAccessItemDto = ApiSchema<'ServiceEmployeeAccessItemDto'>;
export type EmployeeServiceAccessItemDto = ApiSchema<'EmployeeServiceAccessItemDto'>;

export function getEmployeesByService(serviceId: string) {
  return browserApiFetch<ReadonlyArray<ServiceEmployeeAccessItemDto>>(
    `/api/v1/access/assignments/by-service/${encodeURIComponent(serviceId)}`
  );
}

export function getServicesByEmployee(employeeId: string) {
  return browserApiFetch<ReadonlyArray<EmployeeServiceAccessItemDto>>(
    `/api/v1/access/assignments/by-employee/${encodeURIComponent(employeeId)}`
  );
}

export function grantEmployeeAccess(
  payload: ApiSchema<'GrantEmployeeAccessRequest'>,
  idempotencyKey?: string
) {
  return browserApiFetch<ApiSchema<'EmployeeAccessGrantedDto'>>('/api/v1/access/assignments/grant', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'acc-grant',
    idempotencyKey
  });
}

export function removeEmployeeAccess(
  assignmentId: string,
  payload: ApiSchema<'RemoveEmployeeAccessRequest'>
) {
  return browserApiFetch<ApiSchema<'EmployeeAccessRemovedDto'>>(
    `/api/v1/access/assignments/${encodeURIComponent(assignmentId)}/remove`,
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'acc-remove'
    }
  );
}
