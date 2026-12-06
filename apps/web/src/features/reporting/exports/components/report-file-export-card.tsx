'use client';

import { useState } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  downloadReportFile,
  previewReportExport,
  type ReportFileFormat,
  type ReportFileKey,
  type ReportPreviewResponse
} from '../api/reporting-files.client';

const FORMAT_OPTIONS: readonly { format: ReportFileFormat; label: string }[] = [
  { format: 'xlsx', label: 'Export Excel (.xlsx)' },
  { format: 'csv', label: 'Export CSV (.csv)' },
  { format: 'pdf', label: 'Export PDF (.pdf)' },
  { format: 'docx', label: 'Export Word (.docx)' }
];

const MONTHS = [
  'January', 'February', 'March', 'April', 'May', 'June',
  'July', 'August', 'September', 'October', 'November', 'December'
];

export function ReportFileExportCard() {
  const now = new Date();
  const [reportKey, setReportKey] = useState<ReportFileKey>('users-access-summary');
  const [year, setYear] = useState<number>(now.getUTCFullYear());
  const [month, setMonth] = useState<number>(now.getUTCMonth() + 1);
  const [includeInactive, setIncludeInactive] = useState(false);
  const [includeVoided, setIncludeVoided] = useState(false);
  const [preview, setPreview] = useState<ReportPreviewResponse | null>(null);
  const [downloadedNotice, setDownloadedNotice] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [busyKey, setBusyKey] = useState<'preview' | ReportFileFormat | null>(null);

  const isMonthlyPurchases = reportKey === 'monthly-system-purchases';
  const yearOptions = Array.from({ length: 6 }, (_, i) => {
    const y = now.getUTCFullYear() - i;
    return { value: String(y), label: String(y) };
  });

  const buildParams = () => ({
    reportKey,
    year: isMonthlyPurchases ? year : undefined,
    month: isMonthlyPurchases ? month : undefined,
    includeInactive: !isMonthlyPurchases ? includeInactive : undefined,
    includeVoided
  });

  const handlePreview = async () => {
    if (busyKey !== null) return;
    setApiError(null);
    setDownloadedNotice(null);
    setBusyKey('preview');
    try {
      const res = await previewReportExport(buildParams());
      setPreview(res);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Unable to preview report metrics.' }, 500)
      );
    } finally {
      setBusyKey(null);
    }
  };

  const handleDownload = async (format: ReportFileFormat) => {
    if (busyKey !== null) return;
    setApiError(null);
    setDownloadedNotice(null);
    setBusyKey(format);
    try {
      const { fileName } = await downloadReportFile(buildParams(), format);
      setDownloadedNotice(`Downloaded ${fileName}`);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: `Failed to download ${format.toUpperCase()} report.` }, 500)
      );
    } finally {
      setBusyKey(null);
    }
  };

  return (
    <section
      aria-labelledby="file-report-export-heading"
      style={{
        marginBlockStart: '1.75rem',
        padding: '1.25rem',
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.75rem',
        background: 'var(--surface-card)'
      }}
    >
      <h2 id="file-report-export-heading" style={{ marginBlockStart: 0, fontSize: '1.125rem' }}>
        Downloadable Reports (.xlsx, .csv, .pdf, .docx)
      </h2>
      <p style={{ marginBlockStart: 0, color: 'var(--text-muted)', fontSize: '0.875rem' }}>
        Generate server-authorized operational reports with KPI summaries, system breakdowns, and currency-safe monthly purchase ledgers.
      </p>

      <UnderstandableErrorSummary error={apiError} />

      {downloadedNotice ? (
        <AlertBanner tone="success" title={downloadedNotice}>
          File generated directly from live PostgreSQL records.
        </AlertBanner>
      ) : null}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(14rem, 1fr))', gap: '0.75rem' }}>
        <AccessibleField id="file-report-dataset" label="Report Dataset" required>
          {(aria) => (
            <Select
              {...aria}
              value={reportKey}
              onChange={(e) => {
                setReportKey(e.target.value as ReportFileKey);
                setPreview(null);
                setDownloadedNotice(null);
              }}
              options={[
                { value: 'users-access-summary', label: 'Users & System Access Coverage' },
                { value: 'monthly-system-purchases', label: 'Monthly System Purchases & Spend' }
              ]}
            />
          )}
        </AccessibleField>

        {isMonthlyPurchases ? (
          <>
            <AccessibleField id="file-report-year" label="Year" required>
              {(aria) => (
                <Select {...aria} value={String(year)} onChange={(e) => setYear(Number(e.target.value))} options={yearOptions} />
              )}
            </AccessibleField>
            <AccessibleField id="file-report-month" label="Month" required>
              {(aria) => (
                <Select
                  {...aria}
                  value={String(month)}
                  onChange={(e) => setMonth(Number(e.target.value))}
                  options={MONTHS.map((m, i) => ({ value: String(i + 1), label: m }))}
                />
              )}
            </AccessibleField>
          </>
        ) : null}
      </div>

      <div style={{ display: 'flex', gap: '1.25rem', flexWrap: 'wrap', marginBlockStart: '0.75rem', fontSize: '0.85rem' }}>
        {!isMonthlyPurchases ? (
          <label style={{ display: 'inline-flex', alignItems: 'center', gap: '0.4rem', cursor: 'pointer' }}>
            <input type="checkbox" checked={includeInactive} onChange={(e) => setIncludeInactive(e.target.checked)} />
            Include inactive users
          </label>
        ) : null}
        <label style={{ display: 'inline-flex', alignItems: 'center', gap: '0.4rem', cursor: 'pointer' }}>
          <input type="checkbox" checked={includeVoided} onChange={(e) => setIncludeVoided(e.target.checked)} />
          {isMonthlyPurchases ? 'Include voided ledger rows' : 'Include removed access grants'}
        </label>
      </div>

      {preview ? (
        <div
          aria-label="Report KPI Preview"
          style={{
            display: 'grid',
            gridTemplateColumns: 'repeat(auto-fit, minmax(11rem, 1fr))',
            gap: '0.6rem',
            marginBlockStart: '0.9rem'
          }}
        >
          {preview.kpis.map((kpi) => (
            <div
              key={kpi.label}
              style={{
                padding: '0.65rem 0.75rem',
                borderRadius: '0.5rem',
                border: '1px solid var(--border-subtle)',
                background: 'var(--surface-canvas)'
              }}
            >
              <div style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>{kpi.label}</div>
              <div style={{ fontSize: '1.05rem', fontWeight: 700 }}>{kpi.value}</div>
              {kpi.detail ? <div style={{ fontSize: '0.72rem', color: 'var(--text-muted)' }}>{kpi.detail}</div> : null}
            </div>
          ))}
        </div>
      ) : null}

      <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap', marginBlockStart: '0.9rem' }}>
        <Button type="button" disabled={busyKey !== null} onClick={() => void handlePreview()}>
          {busyKey === 'preview' ? 'Loading Preview...' : 'Preview Metrics'}
        </Button>
        {FORMAT_OPTIONS.map((opt) => (
          <Button
            key={opt.format}
            type="button"
            variant={opt.format === 'xlsx' ? 'primary' : undefined}
            disabled={busyKey !== null}
            onClick={() => void handleDownload(opt.format)}
          >
            {busyKey === opt.format ? `Generating ${opt.format.toUpperCase()}...` : opt.label}
          </Button>
        ))}
      </div>
    </section>
  );
}
