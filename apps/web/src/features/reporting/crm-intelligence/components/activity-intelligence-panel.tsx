'use client';

import { useEffect, useState } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  analyzeCrmActivityLogs,
  downloadCrmActivityLogsExport,
  parseExclusionList,
  readFileAsBase64
} from '../api/crm-intelligence.client';
import type { CrmActivityReport, CrmBinaryFormat } from '../api/crm-intelligence.types';
import { ActivityActorDetailView } from './activity-actor-detail-view';
import { ActivityPeopleOverview } from './activity-people-overview';
import { CrmActorFilterMatrix } from './crm-actor-filter-matrix';
import { ForwardCrmReportModal } from './forward-crm-report-modal';

function isoOffset(daysOffset: number): string {
  return new Date(Date.now() + daysOffset * 86_400_000).toISOString().slice(0, 10);
}

export interface ActivityIntelligencePanelProps {
  readonly biginConnected?: boolean;
}

export function ActivityIntelligencePanel({ biginConnected = false }: ActivityIntelligencePanelProps) {
  const [sourceMode, setSourceMode] = useState<'bigin-live' | 'file-upload'>(
    biginConnected ? 'bigin-live' : 'file-upload'
  );
  const [auditFile, setAuditFile] = useState<File | null>(null);
  const [scheduleFile, setScheduleFile] = useState<File | null>(null);
  const [activityStart, setActivityStart] = useState(isoOffset(-6));
  const [activityDays, setActivityDays] = useState(7);
  const [planningStart, setPlanningStart] = useState(isoOffset(1));
  const [planningEnd, setPlanningEnd] = useState(isoOffset(7));
  const [lowThreshold, setLowThreshold] = useState(2);
  const [planConfirmed, setPlanConfirmed] = useState(false);
  const [excludedRaw, setExcludedRaw] = useState('');
  const [includedDoneBy, setIncludedDoneBy] = useState<string[]>([]);
  const [actorPurposes, setActorPurposes] = useState<Record<string, string>>({});
  const [filterTouched, setFilterTouched] = useState(false);
  const [forwardOpen, setForwardOpen] = useState(false);
  const [report, setReport] = useState<CrmActivityReport | null>(null);
  const [selectedPerson, setSelectedPerson] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [busy, setBusy] = useState<'analyze' | CrmBinaryFormat | 'person-pdf' | null>(null);

  useEffect(() => {
    if (biginConnected && !auditFile) setSourceMode('bigin-live');
  }, [biginConnected, auditFile]);

  const useLive = sourceMode === 'bigin-live';

  const buildPayload = async (useIncludedFilter: boolean, personOverride?: string | null) => {
    if (!useLive && !auditFile) {
      throw new ApiClientError(
        translateProblemDetails({ detail: 'Select a Bigin Audit Log export (.csv or .xlsx) or switch to Zoho Bigin Live API.' }, 400)
      );
    }
    return {
      useZohoBiginLive: useLive,
      auditFileName: useLive ? 'zoho-bigin-audit-live.csv' : auditFile!.name,
      auditFileBase64: useLive ? '' : await readFileAsBase64(auditFile!),
      activityStart, activityDays, planningStart, planningEnd, lowThreshold,
      scheduleFileName: useLive ? null : (scheduleFile?.name ?? null),
      scheduleFileBase64: useLive ? null : (scheduleFile ? await readFileAsBase64(scheduleFile) : null),
      planCompleteConfirmed: useLive ? true : planConfirmed,
      excludedDoneBy: parseExclusionList(excludedRaw),
      selectedPerson: personOverride ?? null,
      includedDoneBy: useIncludedFilter && includedDoneBy.length > 0 ? includedDoneBy : undefined,
      actorPurposes: Object.keys(actorPurposes).length > 0 ? actorPurposes : undefined
    };
  };

  const runAnalysis = async (useIncludedFilter: boolean) => {
    if (busy) return;
    setApiError(null); setNotice(null); setBusy('analyze');
    try {
      const res = await analyzeCrmActivityLogs(await buildPayload(useIncludedFilter));
      setReport(res);
      setSelectedPerson(res.actors[0]?.personName ?? null);
      if (!useIncludedFilter) {
        setIncludedDoneBy(res.discoveredActors.filter((a) => a.isIncluded).map((a) => a.crmName));
        setActorPurposes(Object.fromEntries(res.discoveredActors.map((a) => [a.crmName, a.purposeTag])));
        setFilterTouched(false);
      }
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Unable to analyze CRM Activity Logs.' }, 500));
    } finally { setBusy(null); }
  };

  const handleExport = async (format: CrmBinaryFormat, personOverride?: string | null) => {
    if (busy) return;
    setApiError(null); setNotice(null); setBusy(personOverride ? 'person-pdf' : format);
    try {
      const { fileName } = await downloadCrmActivityLogsExport(await buildPayload(filterTouched, personOverride), format);
      setNotice(`Downloaded ${fileName}`);
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: `Failed to export ${format.toUpperCase()} activity report.` }, 500));
    } finally { setBusy(null); }
  };

  const selectedActor = report?.actors.find((a) => a.personName === selectedPerson) ?? null;
  const canForward = useLive ? biginConnected : Boolean(auditFile);

  return (
    <section aria-labelledby="activity-intel-heading" className="rounded-xl border border-border-subtle bg-surface-card p-5">
      <h2 id="activity-intel-heading" className="mt-0 mb-1 text-base font-bold text-text-primary">
        Activity Intelligence &amp; Talk KPI Workspace
      </h2>
      <p className="mt-0 mb-4 text-xs text-text-muted">
        Evaluates the 9-column Zoho Bigin GET-Only reconstructed Audit Ledger (Tasks, Events, Calls, Notes + live Schedule) or manual CSV/XLSX exports with 15-minute burst-deduplicated Talk KPIs.
      </p>

      <UnderstandableErrorSummary error={apiError} />
      {notice ? <AlertBanner tone="success" title={notice} /> : null}

      <fieldset className="mb-3 rounded-lg border border-border-subtle bg-surface-canvas p-2.5">
        <legend className="px-1 text-xs font-bold text-[#7A159D]">Data Source</legend>
        <div className="flex flex-wrap gap-4 text-xs">
          <label className="inline-flex cursor-pointer items-center gap-1.5 font-semibold">
            <input type="radio" name="act-source" checked={useLive} onChange={() => setSourceMode('bigin-live')} className="accent-[#7A159D]" />
            Zoho Bigin Live API Gateway (Reconstructed 9-Column Audit + Live Schedule)
          </label>
          <label className="inline-flex cursor-pointer items-center gap-1.5 font-semibold">
            <input type="radio" name="act-source" checked={!useLive} onChange={() => setSourceMode('file-upload')} className="accent-[#7A159D]" />
            Upload Manual Audit Export (.csv / .xlsx — for 3-year / admin events)
          </label>
        </div>
      </fieldset>

      <div className="grid grid-cols-1 gap-3 md:grid-cols-2 lg:grid-cols-4">
        {!useLive ? (
          <>
            <AccessibleField id="act-audit-file" label="Audit Log Export (.csv / .xlsx)" required>
              {(aria) => <input {...aria} type="file" accept=".csv,.xlsx" onChange={(e) => { setAuditFile(e.target.files?.[0] ?? null); setFilterTouched(false); }} className="block w-full rounded-lg border border-border-subtle bg-surface-canvas px-2.5 py-2 text-xs" />}
            </AccessibleField>
            <AccessibleField id="act-schedule-file" label="Optional Schedule Export (.csv / .xlsx)">
              {(aria) => <input {...aria} type="file" accept=".csv,.xlsx" onChange={(e) => setScheduleFile(e.target.files?.[0] ?? null)} className="block w-full rounded-lg border border-border-subtle bg-surface-canvas px-2.5 py-2 text-xs" />}
            </AccessibleField>
          </>
        ) : null}
        <AccessibleField id="act-start" label="Activity Start Date" required>
          {(aria) => <Input {...aria} type="date" value={activityStart} onChange={(e) => setActivityStart(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="act-days" label="Activity Days (1-366)" required>
          {(aria) => <Input {...aria} type="number" min={1} max={366} value={String(activityDays)} onChange={(e) => setActivityDays(Math.max(1, Number(e.target.value) || 7))} />}
        </AccessibleField>
        <AccessibleField id="act-plan-start" label="Planning Window Start" required>
          {(aria) => <Input {...aria} type="date" value={planningStart} onChange={(e) => setPlanningStart(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="act-plan-end" label="Planning Window End" required>
          {(aria) => <Input {...aria} type="date" value={planningEnd} onChange={(e) => setPlanningEnd(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="act-threshold" label="Low-Activity Threshold">
          {(aria) => <Input {...aria} type="number" min={0} max={500} value={String(lowThreshold)} onChange={(e) => setLowThreshold(Math.max(0, Number(e.target.value) || 0))} />}
        </AccessibleField>
        <AccessibleField id="act-excluded" label="Excluded Done By Actors">
          {(aria) => <Input {...aria} type="text" placeholder="Comma-separated names" value={excludedRaw} onChange={(e) => setExcludedRaw(e.target.value)} />}
        </AccessibleField>
      </div>

      {!useLive ? (
        <label className="mt-3 inline-flex cursor-pointer items-center gap-2 text-xs text-text-primary">
          <input type="checkbox" checked={planConfirmed} onChange={(e) => setPlanConfirmed(e.target.checked)} className="accent-[#7A159D]" />
          Confirm optional schedule export covers all open Tasks / Events for the planning window
        </label>
      ) : null}

      <div className="mt-4 flex flex-wrap gap-2.5">
        <Button variant="primary" disabled={busy !== null} onClick={() => void runAnalysis(false)}>
          {busy === 'analyze' ? 'Analyzing Audit Logs...' : useLive ? 'Analyze Live Bigin Activity & Talk KPI' : 'Analyze Activity & Talk KPI'}
        </Button>
        <Button disabled={busy !== null} onClick={() => void handleExport('xlsx')}>
          {busy === 'xlsx' ? 'Exporting Workbook...' : 'Export Excel (.xlsx)'}
        </Button>
        <Button disabled={busy !== null} onClick={() => void handleExport('csv')}>
          {busy === 'csv' ? 'Exporting CSV...' : 'Export CSV (.csv)'}
        </Button>
        <Button disabled={busy !== null} onClick={() => void handleExport('pdf')}>
          {busy === 'pdf' ? 'Exporting PDF...' : 'Export All People A3 PDF (.pdf)'}
        </Button>
        <Button disabled={!canForward || busy !== null} onClick={() => setForwardOpen(true)}>
          Forward / Schedule to Google Chat…
        </Button>
      </div>

      {report ? (
        <div className="mt-5 flex flex-col gap-5">
          <CrmActorFilterMatrix
            actors={report.discoveredActors}
            includedNames={includedDoneBy}
            actorPurposes={actorPurposes}
            metricLabel="Audit Rows"
            busy={busy === 'analyze'}
            onChangeSelection={(nextInc, nextPurp) => {
              setIncludedDoneBy(nextInc);
              setActorPurposes(nextPurp);
              setFilterTouched(true);
            }}
            onApplyFilter={() => void runAnalysis(true)}
          />
          <ActivityPeopleOverview report={report} selectedPerson={selectedPerson} onSelectPerson={setSelectedPerson} />
          <ActivityActorDetailView
            report={report}
            selectedActor={selectedActor}
            busy={busy}
            onExportPersonPdf={(name) => void handleExport('pdf', name)}
          />
        </div>
      ) : null}

      {canForward ? (
        <ForwardCrmReportModal
          open={forwardOpen}
          onClose={() => setForwardOpen(false)}
          reportKind="ActivityLogs"
          defaultTitle={`Activity & Talk KPI (${activityStart}, ${activityDays}d)`}
          defaultPurpose="Talk KPI Coaching & Activity Review"
          useZohoBiginLive={useLive}
          primaryFileName={useLive ? 'zoho-bigin-audit-live.csv' : auditFile!.name}
          readPrimaryBase64={useLive ? async () => '' : () => readFileAsBase64(auditFile!)}
          scheduleFileName={useLive ? null : (scheduleFile?.name ?? null)}
          readScheduleBase64={!useLive && scheduleFile ? () => readFileAsBase64(scheduleFile) : undefined}
          filter={{
            activityStart,
            activityDays,
            planningStart,
            planningEnd,
            lowThreshold,
            planCompleteConfirmed: useLive ? true : planConfirmed,
            includedActors: filterTouched ? includedDoneBy : [],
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
