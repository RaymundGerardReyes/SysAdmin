import { Badge, type BadgeTone } from '@/components/ui/badge';
import { formatIsoDate } from '@/lib/utils/dates';

export interface SyncHealthIndicatorProps {
  readonly status: string;
  readonly lastSyncedAtUtc?: string | null;
  readonly lastObservedAtUtc?: string | null;
}

export function SyncHealthIndicator({
  status,
  lastSyncedAtUtc,
  lastObservedAtUtc
}: SyncHealthIndicatorProps) {
  const tone: BadgeTone =
    status === 'Healthy'
      ? 'success'
      : status === 'DegradedFallback' || status === 'PendingInitialSync' || status === 'AwaitingFirstSync'
        ? 'warning'
        : 'danger';

  const timestamp = lastSyncedAtUtc ?? lastObservedAtUtc ?? null;

  return (
    <div style={{ display: 'inline-flex', alignItems: 'center', gap: '0.5rem', flexWrap: 'wrap' }}>
      <Badge tone={tone}>Registry Sync: {status}</Badge>
      <span style={{ fontSize: '0.8125rem', color: 'var(--text-muted)' }}>
        Last observed: {formatIsoDate(timestamp)}
      </span>
    </div>
  );
}
