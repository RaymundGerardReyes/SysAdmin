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
  success: 'border-status-success/35 text-[#18714d] bg-[#e9f5ee] dark:text-green-200 dark:bg-green-950',
  warning: 'border-status-warning/35 text-[#814600] bg-[#fff4de] dark:text-amber-200 dark:bg-amber-950',
  danger: 'border-status-danger/35 text-[#ab2626] bg-[#fdeded] dark:text-red-200 dark:bg-red-950'
};

export function Badge({ tone, variant, className, children }: BadgeProps) {
  const effectiveTone = tone ?? variant ?? 'neutral';
  return (
    <span
      data-tone={effectiveTone}
      className={cn(
        'inline-flex items-center gap-1 min-h-6 max-w-full rounded-md px-2 py-0.5 text-xs font-semibold wrap-anywhere',
        TONE_CLASSES[effectiveTone],
        className
      )}
    >
      {children}
    </span>
  );
}
