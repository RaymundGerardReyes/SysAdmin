'use client';

import { useState } from 'react';
import { SyncHealthIndicator } from '@/components/status/sync-health-indicator';
import { Button } from '@/components/ui/button';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import {
  triggerLoginRegistrySync,
  type LoginRegistrySyncHealthDto,
  type LoginRegistrySyncResultDto
} from '../api/users.client';

export interface LoginRegistrySyncCardProps {
  readonly initialHealth: LoginRegistrySyncHealthDto;
}

export function LoginRegistrySyncCard({ initialHealth }: LoginRegistrySyncCardProps) {
  const [health] = useState(initialHealth);
  const [lastResult, setLastResult] = useState<LoginRegistrySyncResultDto | null>(null);
  const [error, setError] = useState<TranslatedUiError | null>(null);
  const [isRunning, setIsRunning] = useState(false);

  const runSync = async (mode: 'DryRun' | 'Apply') => {
    setError(null);
    setIsRunning(true);
    try {
      const result = await triggerLoginRegistrySync(mode);
      setLastResult(result);
    } catch (err) {
      if (err instanceof ApiClientError) setError(err.translated);
    } finally {
      setIsRunning(false);
    }
  };

  return (
    <section
      style={{
        background: 'var(--surface-card)',
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.75rem',
        padding: '1.25rem'
      }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '1rem', flexWrap: 'wrap' }}>
        <div>
          <h2 style={{ margin: 0, fontSize: '1.125rem' }}>Login Registry Shadow Sync</h2>
          <p style={{ margin: '0.25rem 0 0', color: 'var(--text-muted)', fontSize: '0.875rem' }}>
            Tracked shadow rows: <strong>{String(health.trackedShadowRowCount)}</strong> (fail-closed last-known-good cache)
          </p>
        </div>
        <SyncHealthIndicator status={health.status} lastObservedAtUtc={health.lastObservedAtUtc} />
      </div>

      <UnderstandableErrorSummary error={error} />

      <div style={{ display: 'flex', gap: '0.75rem', marginBlockStart: '1rem', flexWrap: 'wrap' }}>
        <Button type="button" disabled={isRunning} onClick={() => void runSync('DryRun')}>
          Run Dry-Run Diff
        </Button>
        <Button type="button" variant="primary" disabled={isRunning} onClick={() => void runSync('Apply')}>
          Apply Controlled Sync
        </Button>
      </div>

      {lastResult ? (
        <p role="status" style={{ marginBlockStart: '0.875rem', fontSize: '0.875rem' }}>
          Completed <strong>{lastResult.mode}</strong>: observed {String(lastResult.observedRows)} rows, updated{' '}
          {String(lastResult.updatedUsers)} users, revoked {String(lastResult.revokedSessions)} sessions.
        </p>
      ) : null}
    </section>
  );
}
