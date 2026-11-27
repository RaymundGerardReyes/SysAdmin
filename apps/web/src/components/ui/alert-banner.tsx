import type { ReactNode } from 'react';

export interface AlertBannerProps {
  readonly tone?: 'info' | 'success' | 'warning' | 'danger';
  readonly title: string;
  readonly role?: 'status' | 'alert';
  readonly correlationId?: string;
  readonly actions?: ReactNode;
  readonly children?: ReactNode;
}

export function AlertBanner({
  tone = 'info',
  title,
  role,
  correlationId,
  actions,
  children
}: AlertBannerProps) {
  const effectiveRole = role ?? (tone === 'danger' || tone === 'warning' ? 'alert' : 'status');
  const accent =
    tone === 'danger'
      ? 'var(--status-danger)'
      : tone === 'warning'
        ? 'var(--status-warning)'
        : tone === 'success'
          ? 'var(--status-success)'
          : 'var(--brand-accent)';

  return (
    <div
      role={effectiveRole}
      style={{
        padding: '0.875rem 1rem',
        marginBlockEnd: '1rem',
        borderRadius: '0.5rem',
        border: '1px solid var(--border-subtle)',
        borderInlineStart: `4px solid ${accent}`,
        background: 'var(--surface-card)'
      }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', gap: '1rem', flexWrap: 'wrap' }}>
        <div>
          <strong style={{ display: 'block', marginBlockEnd: children ? '0.25rem' : 0 }}>{title}</strong>
          {children ? <div style={{ fontSize: '0.9375rem' }}>{children}</div> : null}
          {correlationId ? (
            <p style={{ margin: '0.375rem 0 0', fontSize: '0.8125rem', color: 'var(--text-muted)' }}>
              Correlation ID: <code>{correlationId}</code>
            </p>
          ) : null}
        </div>
        {actions ? <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>{actions}</div> : null}
      </div>
    </div>
  );
}
