import type { ReactNode } from 'react';
import { AlertBanner } from './alert-banner';
import type { TranslatedUiError } from '@/lib/api/error-translator';

export function WorkspacePanel({ title, children }: { readonly title: string; readonly children: ReactNode }) {
  return (
    <section className="eq-panel flex flex-col gap-3" aria-label={title}>
      <h2 className="text-base">{title}</h2>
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
