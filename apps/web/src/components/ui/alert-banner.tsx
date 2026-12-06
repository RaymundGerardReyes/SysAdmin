import type { ReactNode } from 'react';
import { cn } from '@/lib/utils/cn';

export interface AlertBannerProps {
  readonly tone?: 'info' | 'success' | 'warning' | 'danger';
  readonly title: string;
  readonly role?: 'status' | 'alert';
  readonly correlationId?: string;
  readonly actions?: ReactNode;
  readonly children?: ReactNode;
}

const ACCENT_BORDER: Record<NonNullable<AlertBannerProps['tone']>, string> = {
  info: 'border-s-brand-accent',
  success: 'border-s-status-success',
  warning: 'border-s-status-warning',
  danger: 'border-s-status-danger'
};

export function AlertBanner({
  tone = 'info',
  title,
  role,
  correlationId,
  actions,
  children
}: AlertBannerProps) {
  const effectiveRole = role ?? (tone === 'danger' || tone === 'warning' ? 'alert' : 'status');

  return (
    <div
      role={effectiveRole}
      className={cn(
        'mb-4 rounded-xl border border-border-subtle border-s-4 bg-surface-card px-4 py-3.5 shadow-xs',
        ACCENT_BORDER[tone]
      )}
    >
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0 flex-1">
          <strong className="block text-sm font-semibold text-text-primary">{title}</strong>
          {children ? <div className="mt-1 text-sm text-text-primary/90">{children}</div> : null}
          {correlationId ? (
            <p className="mt-1.5 mb-0 text-xs text-text-muted">
              Correlation ID: <code className="font-mono">{correlationId}</code>
            </p>
          ) : null}
        </div>
        {actions ? <div className="flex items-center gap-2">{actions}</div> : null}
      </div>
    </div>
  );
}
