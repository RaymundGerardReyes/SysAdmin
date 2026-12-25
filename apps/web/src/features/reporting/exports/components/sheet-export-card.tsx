'use client';

import { useState } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  exportReportingSummarySheet,
  type ReportingExportDispatchDto
} from '../../search/api/search.client';

export function SheetExportCard() {
  const [reportKey, setReportKey] = useState('SubscriptionDueSummary');
  const [targetSpreadsheetId, setTargetSpreadsheetId] = useState('');
  const [result, setResult] = useState<ReportingExportDispatchDto | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [busyMode, setBusyMode] = useState<'dry' | 'live' | null>(null);

  const runExport = async (dryRun: boolean) => {
    if (busyMode !== null) return;
    setApiError(null);
    setResult(null);
    setBusyMode(dryRun ? 'dry' : 'live');
    try {
      const res = await exportReportingSummarySheet({
        reportKey,
        targetSpreadsheetId: targetSpreadsheetId.trim() || null,
        dryRun
      });
      setResult(res);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to dispatch reporting sheet export.' }, 500)
      );
    } finally {
      setBusyMode(null);
    }
  };

  return (
    <section
      aria-labelledby="sheet-export-heading"
      style={{
        marginBlockStart: '1.75rem',
        padding: '1.25rem',
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.75rem',
        background: 'var(--surface-card)'
      }}
    >
      <h2 id="sheet-export-heading" style={{ marginBlockStart: 0, fontSize: '1.125rem' }}>
        Export Summary to Google Sheets
      </h2>
      <p style={{ marginBlockStart: 0, color: 'var(--text-muted)', fontSize: '0.875rem' }}>
        Preview row counts synchronously or queue an audited outbox export to Google Sheets (zero HTTP I/O inside DB locks).
      </p>

      <UnderstandableErrorSummary error={apiError} />
      {result ? (
        <AlertBanner
          tone="success"
          title={
            result.isDryRun
              ? `Dry-Run Preview: ${String(result.estimatedRowCount)} row(s) ready for ${result.reportKey}`
              : `Live Export Queued (${String(result.estimatedRowCount)} row(s))`
          }
        >
          {result.isDryRun
            ? 'No external Google Sheets write was performed.'
            : `Outbox Event ID: ${result.queuedOutboxEventId ?? 'queued'}`}
        </AlertBanner>
      ) : null}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(16rem, 1fr))', gap: '0.75rem' }}>
        <AccessibleField id="rpt-export-key" label="Summary Dataset" required>
          {(aria) => (
            <Select
              {...aria}
              value={reportKey}
              onChange={(e) => setReportKey(e.target.value)}
              options={[
                { value: 'SubscriptionDueSummary', label: 'SubscriptionDueSummary (Active Subscriptions)' }
              ]}
            />
          )}
        </AccessibleField>
        <AccessibleField
          id="rpt-export-sheet"
          label="Target Spreadsheet ID (Optional)"
          hint="Leave blank to use configured ReportingSpreadsheetId"
        >
          {(aria) => (
            <Input
              {...aria}
              isCodeOrIdentifier
              value={targetSpreadsheetId}
              onChange={(e) => setTargetSpreadsheetId(e.target.value)}
            />
          )}
        </AccessibleField>
      </div>

      <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap', marginBlockStart: '0.75rem' }}>
        <Button type="button" disabled={busyMode !== null} onClick={() => void runExport(true)}>
          {busyMode === 'dry' ? 'Previewing...' : 'Dry-Run Preview'}
        </Button>
        <Button type="button" variant="primary" disabled={busyMode !== null} onClick={() => void runExport(false)}>
          {busyMode === 'live' ? 'Queuing...' : 'Queue Live Export'}
        </Button>
      </div>
    </section>
  );
}
