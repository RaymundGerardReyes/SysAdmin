import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type PurchaseRequestDetailsDto = ApiSchema<'PurchaseRequestDetailsDto'>;
export type SavePurchaseRequestDetailsRequest = ApiSchema<'SavePurchaseRequestDetailsRequest'>;
export type PurchaseRequestDto = ApiSchema<'PurchaseRequestDto'>;
export type VatStatus = ApiSchema<'VatStatus'>;

const baseUrl = (subscriptionId: string) =>
  `/api/v1/billing/subscriptions/${encodeURIComponent(subscriptionId)}/purchase-request`;

export const renewalSummaryUrl = (subscriptionId: string) => `${baseUrl(subscriptionId)}/renewal-summary`;

export function getPurchaseRequestDetails(subscriptionId: string) {
  return browserApiFetch<PurchaseRequestDetailsDto>(baseUrl(subscriptionId));
}

export function listPurchaseRequests(subscriptionId: string) {
  return browserApiFetch<ReadonlyArray<PurchaseRequestDto>>(`${baseUrl(subscriptionId)}s`);
}

export function retryPurchaseRequest(purchaseRequestId: string, expectedRowVersion: number) {
  return browserApiFetch<ApiSchema<'PurchaseRequestRetriedDto'>>(
    `/api/v1/billing/purchase-requests/${encodeURIComponent(purchaseRequestId)}/retry`,
    { method: 'POST', body: { expectedRowVersion }, idempotencyPrefix: 'purchase-request-retry' }
  );
}

export function savePurchaseRequestDetails(subscriptionId: string, payload: SavePurchaseRequestDetailsRequest) {
  return browserApiFetch<PurchaseRequestDetailsDto>(baseUrl(subscriptionId), {
    method: 'PUT',
    body: payload,
    idempotencyPrefix: 'purchase-request-details'
  });
}
