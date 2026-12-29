import type { ReactNode } from 'react';
import { AlertBanner } from './alert-banner';
import type { TranslatedUiError } from '@/lib/api/error-translator';

export function PageHeading({ tag, title, description, children }: {
  tag: string; title: string; description: string; children?: ReactNode;
}) {
  return (
    <header className="eq-heading">
      <div>
        <div className="eq-kicker">{tag}</div>
        <h1 id="main-heading" tabIndex={-1}>{title}</h1>
        <p>{description}</p>
      </div>
      {children}
    </header>
  );
}

export function WorkspacePanel({ title, children, subtitle, action }: {
  readonly title: string; readonly children: ReactNode; subtitle?: string; action?: ReactNode;
}) {
  return (
    <section className="eq-panel flex flex-col gap-[18px]" aria-label={title}>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <div>
          <h2>{title}</h2>
          {subtitle && <p className="mt-1 text-text-muted">{subtitle}</p>}
        </div>
        {action}
      </div>
      {children}
    </section>
  );
}

export function WorkspaceDataError({ error }: { readonly error: TranslatedUiError | null }) {
  if (!error) return null;
  const title = error.status === 403
    ? 'Access restricted'
    : error.status === 404 ? 'Record unavailable' : 'Unable to load data';
  return (
    <AlertBanner tone="warning" title={title} correlationId={error.correlationId}>
      {error.summary}
    </AlertBanner>
  );
}
