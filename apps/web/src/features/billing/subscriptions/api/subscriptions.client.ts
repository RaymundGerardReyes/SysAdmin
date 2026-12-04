import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type SubscriptionDueSummaryDto = ApiSchema<'SubscriptionDueSummaryDto'>;
export type SubscriptionUpdatedDto = ApiSchema<'SubscriptionUpdatedDto'>;
export type CreateSubscriptionRequest = ApiSchema<'CreateSubscriptionRequest'>;
export type UpdateSubscriptionRequest = ApiSchema<'UpdateSubscriptionRequest'>;
export type UpdateVerifiedNextDueRequest = ApiSchema<'UpdateVerifiedNextDueRequest'>;
export type BillingCycle = ApiSchema<'BillingCycle'>;

export function getSubscriptionDueSummary() {
  return browserApiFetch<ReadonlyArray<SubscriptionDueSummaryDto>>(
    '/api/v1/billing/subscriptions/due-summary'
  );
}

export function getSubscriptionById(subscriptionId: string) {
  return browserApiFetch<SubscriptionDueSummaryDto>(
    `/api/v1/billing/subscriptions/${encodeURIComponent(subscriptionId)}`
  );
}

export function createSubscription(payload: CreateSubscriptionRequest) {
  return browserApiFetch<ApiSchema<'SubscriptionCreatedDto'>>('/api/v1/billing/subscriptions', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'sub-create'
  });
}

export function updateSubscription(subscriptionId: string, payload: UpdateSubscriptionRequest) {
  return browserApiFetch<SubscriptionUpdatedDto>(
    `/api/v1/billing/subscriptions/${encodeURIComponent(subscriptionId)}`,
    {
      method: 'PUT',
      body: payload,
      idempotencyPrefix: 'sub-update'
    }
  );
}

export function updateVerifiedNextDue(
  subscriptionId: string,
  payload: UpdateVerifiedNextDueRequest
) {
  return browserApiFetch<ApiSchema<'SubscriptionDueVerifiedDto'>>(
    `/api/v1/billing/subscriptions/${encodeURIComponent(subscriptionId)}/verify-due`,
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'sub-verify-due'
    }
  );
}
