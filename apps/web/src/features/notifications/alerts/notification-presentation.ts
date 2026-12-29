import type { BadgeTone } from '@/components/ui/badge';
import type { IconName } from '@/components/ui/icon';
import { formatIsoDate } from '@/lib/utils/dates';
import type { NotificationItemDto } from '../api/notifications.client';

export interface NotificationGroup {
  readonly key: string;
  readonly latest: NotificationItemDto;
  readonly earlier: ReadonlyArray<NotificationItemDto>;
}

export function severityTone(severity: string): BadgeTone {
  switch (severity) {
    case 'Critical':
    case 'High':
      return 'danger';
    case 'Warning':
      return 'warning';
    default:
      return 'info';
  }
}

export function needsAttention(item: NotificationItemDto): boolean {
  return severityTone(item.severity) !== 'info';
}

export function subjectIcon(item: NotificationItemDto): IconName {
  if (needsAttention(item)) return 'alert';
  switch (item.subjectEntityType) {
    case 'CredentialRelease':
      return 'key';
    case 'AccessAssignment':
    case 'Employee':
      return 'user';
    case 'Subscription':
    case 'Payment':
      return 'card';
    default:
      return 'bell';
  }
}

/** `CredentialRelease` becomes `Credential release`. */
export function humanizeEntityType(value: string): string {
  const words = value.replace(/([a-z0-9])([A-Z])/g, '$1 $2').toLowerCase();
  return words.charAt(0).toUpperCase() + words.slice(1);
}

/** Internal record keys are unreadable in a sentence, so show only a short reference. */
export function shortenRecordKeys(message: string): string {
  return message.replace(/\b([0-9a-f]{8})-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}\b/gi, '$1…');
}

const relative = new Intl.RelativeTimeFormat('en', { numeric: 'auto', style: 'short' });

export function formatRelativeTime(isoUtc: string, now = Date.now()): string {
  const elapsed = Math.floor((now - Date.parse(isoUtc)) / 1000);
  if (Number.isNaN(elapsed) || elapsed < 0) return formatIsoDate(isoUtc);
  if (elapsed < 60) return 'Just now';
  if (elapsed < 3_600) return relative.format(-Math.floor(elapsed / 60), 'minute');
  if (elapsed < 86_400) return relative.format(-Math.floor(elapsed / 3_600), 'hour');
  if (elapsed < 604_800) return relative.format(-Math.floor(elapsed / 86_400), 'day');
  return formatIsoDate(isoUtc);
}

/** Collapses repeats of the same alert, newest first, without hiding how many there are. */
export function groupNotifications(items: ReadonlyArray<NotificationItemDto>): ReadonlyArray<NotificationGroup> {
  const groups = new Map<string, NotificationItemDto[]>();
  const newestFirst = [...items].sort((a, b) => Date.parse(b.occurredAtUtc) - Date.parse(a.occurredAtUtc));
  for (const item of newestFirst) {
    const key = [item.severity, item.triggerType, item.subjectEntityType, item.title].join('|');
    groups.set(key, [...(groups.get(key) ?? []), item]);
  }
  return [...groups].map(([key, [latest, ...earlier]]) => ({ key, latest, earlier }));
}
