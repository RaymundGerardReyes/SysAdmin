'use client';

export interface CreatorAttributionProps {
  readonly displayName?: string | null;
  readonly actorId?: string | null;
  readonly createdAtUtc?: string | null;
}

function formatTimestamp(iso?: string | null): string | null {
  if (!iso) return null;
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return null;
  return new Intl.DateTimeFormat('en-US', {
    year: 'numeric',
    month: 'short',
    day: 'numeric',
    hour: '2-digit',
    minute: '2-digit'
  }).format(date);
}

export function CreatorAttribution({ displayName, actorId, createdAtUtc }: CreatorAttributionProps) {
  const who = displayName?.trim() || actorId?.trim() || 'System';
  const formatted = formatTimestamp(createdAtUtc);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '0.125rem', fontSize: '0.8125rem' }}>
      <span style={{ fontWeight: 600 }}>{who}</span>
      {formatted && createdAtUtc ? (
        <time dateTime={createdAtUtc} style={{ color: 'var(--text-muted)' }}>
          {formatted}
        </time>
      ) : (
        <span style={{ color: 'var(--text-muted)' }}>Timestamp unavailable</span>
      )}
    </div>
  );
}
