import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type SubscriptionDueSummaryDto = ApiSchema<'SubscriptionDueSummaryDto'>;
export type CreateSubscriptionRequest = ApiSchema<'CreateSubscriptionRequest'>;
export type UpdateVerifiedNextDueRequest = ApiSchema<'UpdateVerifiedNextDueRequest'>;

export function getSubscriptionDueSummary() {
  return browserApiFetch<ReadonlyArray<SubscriptionDueSummaryDto>>(
    '/api/v1/billing/subscriptions/due-summary'
  );
}

export function createSubscription(payload: CreateSubscriptionRequest) {
  return browserApiFetch<ApiSchema<'SubscriptionCreatedDto'>>('/api/v1/billing/subscriptions', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'sub-create'
  });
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
