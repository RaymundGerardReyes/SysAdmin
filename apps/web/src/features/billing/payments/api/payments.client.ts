import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type PaymentLedgerItemDto = ApiSchema<'PaymentLedgerItemDto'>;
export type CursorPageOfPaymentLedgerItemDto = ApiSchema<'CursorPageOfPaymentLedgerItemDto'>;
export type RecordPaymentRequest = ApiSchema<'RecordPaymentRequest'>;

export function listPaymentHistory(subscriptionId?: string, cursor?: string) {
  const query = new URLSearchParams();
  if (subscriptionId) query.set('subscriptionId', subscriptionId);
  if (cursor) query.set('cursor', cursor);
  const qs = query.toString();
  return browserApiFetch<CursorPageOfPaymentLedgerItemDto>(
    `/api/v1/billing/payments${qs ? `?${qs}` : ''}`
  );
}

export function recordPaymentTransaction(payload: RecordPaymentRequest) {
  return browserApiFetch<ApiSchema<'PaymentRecordedDto'>>('/api/v1/billing/payments', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'pay-record'
  });
}

export function voidPaymentTransaction(paymentId: string, voidBusinessId: string, auditReason: string) {
  return browserApiFetch<ApiSchema<'PaymentVoidedDto'>>(
    `/api/v1/billing/payments/${encodeURIComponent(paymentId)}/void`,
    {
      method: 'POST',
      body: { voidBusinessId, auditReason },
      idempotencyPrefix: 'pay-void'
    }
  );
}
