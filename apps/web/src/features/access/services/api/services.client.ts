import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type ServiceDto = ApiSchema<'ServiceDto'>;
export type ServiceCreatedDto = ApiSchema<'ServiceCreatedDto'>;
export type CreateServiceRequest = ApiSchema<'CreateServiceRequest'>;
export type CursorPageOfServiceDto = ApiSchema<'CursorPageOfServiceDto'>;

export function listServices(cursor?: string) {
  const qs = cursor ? `?cursor=${encodeURIComponent(cursor)}` : '';
  return browserApiFetch<CursorPageOfServiceDto>(`/api/v1/access/services${qs}`);
}

export function createService(payload: CreateServiceRequest) {
  return browserApiFetch<ServiceCreatedDto>('/api/v1/access/services', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'svc-create'
  });
}
