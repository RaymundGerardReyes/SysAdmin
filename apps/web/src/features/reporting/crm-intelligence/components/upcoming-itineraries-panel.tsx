'use client';

import { useState } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  analyzeUpcomingItineraries,
  downloadUpcomingItinerariesExport,
  parseExclusionList,
  readFileAsBase64
} from '../api/crm-intelligence.client';
import type { CrmBinaryFormat, UpcomingItinerariesReport } from '../api/crm-intelligence.types';
import { CrmActorFilterMatrix } from './crm-actor-filter-matrix';
import { ForwardCrmReportModal } from './forward-crm-report-modal';
import { UpcomingItinerariesResults } from './upcoming-itineraries-results';

function formatIsoDate(d: Date): string {
  return d.toISOString().slice(0, 10);
}

export function UpcomingItinerariesPanel() {
  const today = new Date();
  const nextWeek = new Date(today.getTime() + 6 * 86_400_000);

  const [file, setFile] = useState<File | null>(null);
  const [startDate, setStartDate] = useState(formatIsoDate(today));
  const [endDate, setEndDate] = useState(formatIsoDate(nextWeek));
  const [excludedRaw, setExcludedRaw] = useState('');
  const [includedOwners, setIncludedOwners] = useState<string[]>([]);
  const [actorPurposes, setActorPurposes] = useState<Record<string, string>>({});
  const [filterTouched, setFilterTouched] = useState(false);
  const [forwardOpen, setForwardOpen] = useState(false);
  const [report, setReport] = useState<UpcomingItinerariesReport | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [busy, setBusy] = useState<'analyze' | CrmBinaryFormat | null>(null);

  const buildPayload = async (useIncludedFilter: boolean) => {
    if (!file) {
      throw new ApiClientError(
        translateProblemDetails({ detail: 'Please select a Bigin/CRM Task export (.csv or .xlsx) first.' }, 400)
      );
    }
    return {
      fileName: file.name,
      fileBase64: await readFileAsBase64(file),
      startDate,
      endDate,
      excludedOwners: parseExclusionList(excludedRaw),
      includedOwners: useIncludedFilter && includedOwners.length > 0 ? includedOwners : undefined,
      actorPurposes: Object.keys(actorPurposes).length > 0 ? actorPurposes : undefined
    };
  };

  const runAnalysis = async (useIncludedFilter: boolean) => {
    if (busy) return;
    setApiError(null);
    setNotice(null);
    setBusy('analyze');
    try {
      const res = await analyzeUpcomingItineraries(await buildPayload(useIncludedFilter));
      setReport(res);
      if (!useIncludedFilter) {
        setIncludedOwners(res.discoveredActors.filter((a) => a.isIncluded).map((a) => a.crmName));
        const map: Record<string, string> = {};
        for (const a of res.discoveredActors) map[a.crmName] = a.purposeTag;
        setActorPurposes(map);
        setFilterTouched(false);
      }
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Unable to analyze Upcoming Itineraries export.' }, 500));
    } finally {
      setBusy(null);
    }
  };

  const handleExport = async (format: CrmBinaryFormat) => {
    if (busy) return;
    setApiError(null);
    setNotice(null);
    setBusy(format);
    try {
      const { fileName } = await downloadUpcomingItinerariesExport(await buildPayload(filterTouched), format);
      setNotice(`Downloaded ${fileName}`);
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: `Failed to export ${format.toUpperCase()} itinerary report.` }, 500));
    } finally {
      setBusy(null);
    }
  };

  return (
    <section aria-labelledby="upcoming-itineraries-heading" className="rounded-xl border border-border-subtle bg-surface-card p-5">
      <h2 id="upcoming-itineraries-heading" className="mt-0 mb-1 text-base font-bold text-text-primary">
        Upcoming Itineraries (One-Sheet Planning View)
      </h2>
      <p className="mt-0 mb-4 text-xs text-text-muted">
        Upload a Bigin/CRM Tasks export (.csv or .xlsx) to discover owners, filter included staff with purpose tags, export Excel/CSV/PDF, or forward directly to Google Chat.
      </p>

      <UnderstandableErrorSummary error={apiError} />
      {notice ? <AlertBanner tone="success" title={notice} /> : null}

      <div className="grid grid-cols-1 gap-3 md:grid-cols-2 lg:grid-cols-4">
        <AccessibleField id="itin-file" label="CRM Tasks Export (.csv / .xlsx)" required>
          {(aria) => (
            <input
              {...aria}
              type="file"
              accept=".csv,.xlsx"
              onChange={(e) => { setFile(e.target.files?.[0] ?? null); setFilterTouched(false); }}
              className="block w-full rounded-lg border border-border-subtle bg-surface-canvas px-2.5 py-2 text-xs"
            />
          )}
        </AccessibleField>
        <AccessibleField id="itin-start" label="Window Start Date" required>
          {(aria) => <Input {...aria} type="date" value={startDate} onChange={(e) => setStartDate(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="itin-end" label="Window End Date" required>
          {(aria) => <Input {...aria} type="date" value={endDate} onChange={(e) => setEndDate(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="itin-excluded" label="Excluded Task Owners" hint="Optional comma-separated pre-exclusions">
          {(aria) => <Input {...aria} type="text" placeholder="e.g. Executive Name, Admin Bot" value={excludedRaw} onChange={(e) => setExcludedRaw(e.target.value)} />}
        </AccessibleField>
      </div>

      <div className="mt-4 flex flex-wrap gap-2.5">
        <Button variant="primary" disabled={busy !== null} onClick={() => void runAnalysis(false)}>
          {busy === 'analyze' ? 'Analyzing Tasks...' : 'Analyze Upcoming Itineraries'}
        </Button>
        <Button disabled={busy !== null} onClick={() => void handleExport('xlsx')}>
          {busy === 'xlsx' ? 'Exporting Excel...' : 'Export Excel (.xlsx)'}
        </Button>
        <Button disabled={busy !== null} onClick={() => void handleExport('csv')}>
          {busy === 'csv' ? 'Exporting CSV...' : 'Export CSV (.csv)'}
        </Button>
        <Button disabled={busy !== null} onClick={() => void handleExport('pdf')}>
          {busy === 'pdf' ? 'Exporting PDF...' : 'Export A3 PDF (.pdf)'}
        </Button>
        <Button disabled={!file || busy !== null} onClick={() => setForwardOpen(true)}>
          Forward / Schedule to Google Chat…
        </Button>
      </div>

      {report ? (
        <>
          <CrmActorFilterMatrix
            actors={report.discoveredActors}
            includedNames={includedOwners}
            actorPurposes={actorPurposes}
            metricLabel="Tasks"
            busy={busy === 'analyze'}
            onChangeSelection={(nextInc, nextPurp) => {
              setIncludedOwners(nextInc);
              setActorPurposes(nextPurp);
              setFilterTouched(true);
            }}
            onApplyFilter={() => void runAnalysis(true)}
          />
          <UpcomingItinerariesResults report={report} />
        </>
      ) : null}

      {file ? (
        <ForwardCrmReportModal
          open={forwardOpen}
          onClose={() => setForwardOpen(false)}
          reportKind="UpcomingItineraries"
          defaultTitle={`Upcoming Itineraries (${startDate} to ${endDate})`}
          defaultPurpose="Weekly Field Itinerary Briefing"
          primaryFileName={file.name}
          readPrimaryBase64={() => readFileAsBase64(file)}
          filter={{
            startDate,
            endDate,
            lowThreshold: 2,
            planCompleteConfirmed: false,
            includedActors: filterTouched ? includedOwners : [],
            excludedActors: parseExclusionList(excludedRaw),
            actorPurposes
          }}
          discoveredActors={report?.discoveredActors ?? []}
          onDispatched={(msg) => setNotice(msg)}
        />
      ) : null}
    </section>
  );
}
