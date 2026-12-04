import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type ServiceAccountDto = ApiSchema<'ServiceAccountDto'>;
export type ServiceAccountDetailDto = ApiSchema<'ServiceAccountDetailDto'>;
export type ServiceAccountUpdatedDto = ApiSchema<'ServiceAccountUpdatedDto'>;
export type CreateServiceAccountRequest = ApiSchema<'CreateServiceAccountRequest'>;
export type UpdateServiceAccountRequest = ApiSchema<'UpdateServiceAccountRequest'>;
export type RecordProviderVerificationRequest = ApiSchema<'RecordProviderVerificationRequest'>;

export function listServiceAccounts(serviceId?: string) {
  const qs = serviceId ? `?serviceId=${encodeURIComponent(serviceId)}` : '';
  return browserApiFetch<ReadonlyArray<ServiceAccountDto>>(`/api/v1/access/service-accounts${qs}`);
}

export function getServiceAccountById(serviceAccountId: string) {
  return browserApiFetch<ServiceAccountDetailDto>(
    `/api/v1/access/service-accounts/${encodeURIComponent(serviceAccountId)}`
  );
}

export function createServiceAccount(payload: CreateServiceAccountRequest) {
  return browserApiFetch<ApiSchema<'ServiceAccountCreatedDto'>>('/api/v1/access/service-accounts', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'sa-create'
  });
}

export function updateServiceAccount(
  serviceAccountId: string,
  payload: UpdateServiceAccountRequest
) {
  return browserApiFetch<ServiceAccountUpdatedDto>(
    `/api/v1/access/service-accounts/${encodeURIComponent(serviceAccountId)}`,
    {
      method: 'PUT',
      body: payload,
      idempotencyPrefix: 'sa-update'
    }
  );
}

export function recordProviderVerification(
  serviceAccountId: string,
  payload: RecordProviderVerificationRequest
) {
  return browserApiFetch<ApiSchema<'ProviderVerificationRecordedDto'>>(
    `/api/v1/access/service-accounts/${encodeURIComponent(serviceAccountId)}/verify`,
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'sa-verify'
    }
  );
}

export function updateExternalAccountStatus(
  serviceAccountId: string,
  payload: ApiSchema<'UpdateExternalAccountStatusRequest'>
) {
  return browserApiFetch<ApiSchema<'ExternalAccountStatusUpdatedDto'>>(
    `/api/v1/access/service-accounts/${encodeURIComponent(serviceAccountId)}/status`,
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'sa-status'
    }
  );
}
