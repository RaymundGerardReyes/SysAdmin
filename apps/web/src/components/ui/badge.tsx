import type { ReactNode } from 'react';

export type BadgeTone = 'neutral' | 'info' | 'accent' | 'success' | 'warning' | 'danger';

export interface BadgeProps {
  readonly tone?: BadgeTone;
  readonly variant?: BadgeTone;
  readonly children: ReactNode;
}

const TONE_STYLES: Record<BadgeTone, { border: string; color: string }> = {
  neutral: { border: 'var(--border-subtle)', color: 'var(--text-primary)' },
  info: { border: 'var(--brand-accent)', color: 'var(--brand-accent)' },
  accent: { border: 'var(--brand-accent)', color: 'var(--brand-accent)' },
  success: { border: 'var(--status-success)', color: 'var(--status-success)' },
  warning: { border: 'var(--status-warning)', color: 'var(--status-warning)' },
  danger: { border: 'var(--status-danger)', color: 'var(--status-danger)' }
};

export function Badge({ tone, variant, children }: BadgeProps) {
  const effectiveTone = tone ?? variant ?? 'neutral';
  const palette = TONE_STYLES[effectiveTone];
  return (
    <span
      data-tone={effectiveTone}
      style={{
        display: 'inline-flex',
        alignItems: 'center',
        gap: '0.25rem',
        padding: '0.125rem 0.5rem',
        borderRadius: '999px',
        fontSize: '0.75rem',
        fontWeight: 600,
        border: `1px solid ${palette.border}`,
        color: palette.color,
        background: 'var(--surface-muted)'
      }}
    >
      {children}
    </span>
  );
}
