import type { ReactNode } from 'react';
import { cn } from '@/lib/utils/cn';

export type BadgeTone = 'neutral' | 'info' | 'accent' | 'success' | 'warning' | 'danger';

export interface BadgeProps {
  readonly tone?: BadgeTone;
  readonly variant?: BadgeTone;
  readonly className?: string;
  readonly children: ReactNode;
}

const TONE_CLASSES: Record<BadgeTone, string> = {
  neutral: 'border-border-subtle text-text-primary bg-surface-muted',
  info: 'border-brand-accent/35 text-brand-accent bg-brand-accent/10',
  accent: 'border-brand-accent/35 text-brand-accent bg-brand-accent/10',
  success: 'border-status-success/35 text-status-success bg-status-success/10',
  warning: 'border-status-warning/35 text-status-warning bg-status-warning/10',
  danger: 'border-status-danger/35 text-status-danger bg-status-danger/10'
};

export function Badge({ tone, variant, className, children }: BadgeProps) {
  const effectiveTone = tone ?? variant ?? 'neutral';
  return (
    <span
      data-tone={effectiveTone}
      className={cn(
        'inline-flex items-center gap-1 rounded-full border px-2.5 py-0.5 text-xs font-semibold whitespace-nowrap',
        TONE_CLASSES[effectiveTone],
        className
      )}
    >
      {children}
    </span>
  );
}
