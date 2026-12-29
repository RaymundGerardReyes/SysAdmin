'use client';

import { useEffect, useRef } from 'react';
import { Badge, type BadgeTone } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import type { SeatOutcome, SeatOutcomeKind } from '../hooks/grant-seats';

const OUTCOME_COPY: Record<SeatOutcomeKind, { tone: BadgeTone; label: string; detail?: string }> = {
  granted: { tone: 'success', label: 'Access given' },
  'notice-queued': {
    tone: 'success',
    label: 'Access given',
    detail: 'The Google Chat notification is on its way. Check delivery under Send login.'
  },
  'notice-failed': {
    tone: 'warning',
    label: 'Access given, link not sent',
    detail: 'Choose Send login beside their name to try again.'
  },
  'already-assigned': {
    tone: 'neutral',
    label: 'Already has access',
    detail: 'Nothing changed. This person can already use this login.'
  },
  failed: { tone: 'danger', label: 'Access not given' }
};

export interface GrantResultsPanelProps {
  readonly outcomes: ReadonlyArray<SeatOutcome>;
  readonly progressLabel: string | null;
  readonly onRetryFailed: () => void;
  readonly onDone: () => void;
}

export function GrantResultsPanel({ outcomes, progressLabel, onRetryFailed, onDone }: GrantResultsPanelProps) {
  const headingRef = useRef<HTMLHeadingElement | null>(null);
  useEffect(() => headingRef.current?.focus(), []);

  const failedCount = outcomes.filter((o) => o.kind === 'failed').length;
  const skippedCount = outcomes.filter((o) => o.kind === 'already-assigned').length;
  const grantedCount = outcomes.length - failedCount - skippedCount;
  const summary = [
    `${grantedCount} given access`,
    skippedCount > 0 ? `${skippedCount} already had access` : null,
    failedCount > 0 ? `${failedCount} not given access` : null
  ].filter(Boolean).join(', ');

  return (
    <div>
      <h2 ref={headingRef} tabIndex={-1} className="m-0 text-base font-semibold outline-none">Results: {summary}</h2>
      <ul aria-label="Result for each employee" className="my-3 list-none p-0">
        {outcomes.map(({ employee, kind, detail, correlationId }) => {
          const copy = OUTCOME_COPY[kind];
          return (
            <li key={employee.id} className="border-b border-border-subtle py-2.5 text-sm">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <span className="font-semibold">{employee.derivedFullName} ({employee.businessId})</span>
                <Badge tone={copy.tone}>{copy.label}</Badge>
              </div>
              {detail ? <p className="mt-1 mb-0">{detail}</p> : null}
              {copy.detail ? <p className="mt-1 mb-0 text-text-muted">{copy.detail}</p> : null}
              {correlationId ? (
                <p className="mt-1 mb-0 text-xs text-text-muted">Correlation ID: <code>{correlationId}</code></p>
              ) : null}
            </li>
          );
        })}
      </ul>
      <p role="status" className="m-0 text-sm text-text-muted">{progressLabel}</p>
      <div className="mt-3 flex flex-wrap justify-end gap-3">
        {failedCount > 0 ? (
          <Button onClick={onRetryFailed} disabled={progressLabel !== null}>
            Try again for {failedCount}
          </Button>
        ) : null}
        <Button variant="primary" onClick={onDone} disabled={progressLabel !== null}>Done</Button>
      </div>
    </div>
  );
}
