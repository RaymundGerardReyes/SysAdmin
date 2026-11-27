import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type NotificationInboxPageDto = ApiSchema<'NotificationInboxPageDto'>;
export type NotificationItemDto = ApiSchema<'NotificationItemDto'>;
export type NotificationReadDto = ApiSchema<'NotificationReadDto'>;
export type NotificationRuleDto = ApiSchema<'NotificationRuleDto'>;
export type UpsertRuleRequest = ApiSchema<'UpsertRuleRequest'>;

export function listUserNotifications(unreadOnly = false, cursor?: string) {
  const query = new URLSearchParams();
  if (unreadOnly) query.set('unreadOnly', 'true');
  if (cursor) query.set('cursor', cursor);
  const qs = query.toString();
  return browserApiFetch<NotificationInboxPageDto>(`/api/v1/notifications${qs ? `?${qs}` : ''}`);
}

export function markNotificationRead(notificationId: string, dismiss: boolean, expectedRowVersion: number) {
  return browserApiFetch<NotificationReadDto>(
    `/api/v1/notifications/${encodeURIComponent(notificationId)}/read`,
    {
      method: 'POST',
      body: { dismiss, expectedRowVersion },
      idempotencyPrefix: 'notif-read'
    }
  );
}

export function listNotificationRules() {
  return browserApiFetch<ReadonlyArray<NotificationRuleDto>>('/api/v1/notifications/rules');
}

export function upsertNotificationRule(payload: UpsertRuleRequest) {
  return browserApiFetch<NotificationRuleDto>('/api/v1/notifications/rules', {
    method: 'PUT',
    body: payload,
    idempotencyPrefix: 'notif-rule'
  });
}

export function evaluateFutureDueNotifications() {
  return browserApiFetch<ApiSchema<'FutureDueSweepResultDto'>>('/api/v1/notifications/evaluate-due', {
    method: 'POST',
    idempotencyPrefix: 'notif-sweep'
  });
}

export function dispatchEventNotification(payload: ApiSchema<'DispatchNotificationRequest'>) {
  return browserApiFetch<ApiSchema<'NotificationDispatchedDto'>>('/api/v1/notifications/dispatch', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'notif-dispatch'
  });
}
