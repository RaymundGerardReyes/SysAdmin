import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type ServiceDto = ApiSchema<'ServiceDto'>;
export type ServiceCreatedDto = ApiSchema<'ServiceCreatedDto'>;
export type ServiceUpdatedDto = ApiSchema<'ServiceUpdatedDto'>;
export type CreateServiceRequest = ApiSchema<'CreateServiceRequest'>;
export type UpdateServiceRequest = ApiSchema<'UpdateServiceRequest'>;
export type ServiceStatus = ApiSchema<'ServiceStatus'>;
export type CursorPageOfServiceDto = ApiSchema<'CursorPageOfServiceDto'>;

export function listServices(cursor?: string) {
  const qs = cursor ? `?cursor=${encodeURIComponent(cursor)}` : '';
  return browserApiFetch<CursorPageOfServiceDto>(`/api/v1/access/services${qs}`);
}

export function getServiceById(serviceId: string) {
  return browserApiFetch<ServiceDto>(`/api/v1/access/services/${encodeURIComponent(serviceId)}`);
}

export function createService(payload: CreateServiceRequest) {
  return browserApiFetch<ServiceCreatedDto>('/api/v1/access/services', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'svc-create'
  });
}

export function updateService(serviceId: string, payload: UpdateServiceRequest) {
  return browserApiFetch<ServiceUpdatedDto>(
    `/api/v1/access/services/${encodeURIComponent(serviceId)}`,
    {
      method: 'PUT',
      body: payload,
      idempotencyPrefix: 'svc-update'
    }
  );
}
