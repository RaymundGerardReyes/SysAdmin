'use client';

import { useState } from 'react';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { evaluateFutureDueNotifications } from '../../api/notifications.client';

export function EvaluateDueSweepButton() {
  const [running, setRunning] = useState(false);
  const [summary, setSummary] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleRun = async () => {
    setRunning(true);
    setApiError(null);
    try {
      const res = await evaluateFutureDueNotifications();
      setSummary(
        `Sweep (${res.evaluatedDate}): inspected ${String(res.subscriptionsInspected)} subscription(s), created ${String(res.notificationsCreated)} alert(s), skipped ${String(res.deduplicatedSkips)} duplicate(s).`
      );
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    } finally {
      setRunning(false);
    }
  };

  return (
    <div style={{ marginBlockEnd: '1rem' }}>
      <div style={{ display: 'flex', justifyContent: 'flex-end', marginBlockEnd: summary || apiError ? '0.75rem' : 0 }}>
        <Button type="button" variant="primary" disabled={running} onClick={handleRun}>
          {running ? 'Evaluating Due Subscriptions...' : 'Run Due-Date Sweep Now'}
        </Button>
      </div>
      <UnderstandableErrorSummary error={apiError} />
      {summary ? <AlertBanner tone="success" title={summary} /> : null}
    </div>
  );
}
