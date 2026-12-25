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
  analyzeCrmActivityLogs,
  downloadCrmActivityLogsExport,
  parseExclusionList,
  readFileAsBase64
} from '../api/crm-intelligence.client';
import type { CrmActivityReport, CrmBinaryFormat } from '../api/crm-intelligence.types';
import { ActivityActorDetailView } from './activity-actor-detail-view';
import { ActivityPeopleOverview } from './activity-people-overview';

function isoOffset(daysOffset: number): string {
  return new Date(Date.now() + daysOffset * 86_400_000).toISOString().slice(0, 10);
}

export function ActivityIntelligencePanel() {
  const [auditFile, setAuditFile] = useState<File | null>(null);
  const [scheduleFile, setScheduleFile] = useState<File | null>(null);
  const [activityStart, setActivityStart] = useState(isoOffset(-6));
  const [activityDays, setActivityDays] = useState(7);
  const [planningStart, setPlanningStart] = useState(isoOffset(1));
  const [planningEnd, setPlanningEnd] = useState(isoOffset(7));
  const [lowThreshold, setLowThreshold] = useState(2);
  const [planConfirmed, setPlanConfirmed] = useState(false);
  const [excludedRaw, setExcludedRaw] = useState('');
  const [report, setReport] = useState<CrmActivityReport | null>(null);
  const [selectedPerson, setSelectedPerson] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [busy, setBusy] = useState<'analyze' | 'xlsx' | 'pdf' | 'person-pdf' | null>(null);

  const buildPayload = async (personOverride?: string | null) => {
    if (!auditFile) {
      throw new ApiClientError(
        translateProblemDetails({ detail: 'Please select a Bigin/CRM Audit Log export (.csv or .xlsx) first.' }, 400)
      );
    }
    return {
      auditFileName: auditFile.name,
      auditFileBase64: await readFileAsBase64(auditFile),
      activityStart,
      activityDays,
      planningStart,
      planningEnd,
      lowThreshold,
      scheduleFileName: scheduleFile?.name ?? null,
      scheduleFileBase64: scheduleFile ? await readFileAsBase64(scheduleFile) : null,
      planCompleteConfirmed: planConfirmed,
      excludedDoneBy: parseExclusionList(excludedRaw),
      selectedPerson: personOverride ?? null
    };
  };

  const handleAnalyze = async () => {
    if (busy) return;
    setApiError(null);
    setNotice(null);
    setBusy('analyze');
    try {
      const res = await analyzeCrmActivityLogs(await buildPayload());
      setReport(res);
      setSelectedPerson(res.actors[0]?.personName ?? null);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Unable to analyze CRM Activity Logs.' }, 500)
      );
    } finally {
      setBusy(null);
    }
  };

  const handleExport = async (format: CrmBinaryFormat, personOverride?: string | null) => {
    if (busy) return;
    setApiError(null);
    setNotice(null);
    setBusy(personOverride ? 'person-pdf' : format);
    try {
      const { fileName } = await downloadCrmActivityLogsExport(await buildPayload(personOverride), format);
      setNotice(`Downloaded ${fileName}`);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: `Failed to export ${format.toUpperCase()} activity report.` }, 500)
      );
    } finally {
      setBusy(null);
    }
  };

  const selectedActor = report?.actors.find((a) => a.personName === selectedPerson) ?? null;

  return (
    <section aria-labelledby="activity-intel-heading" className="rounded-xl border border-border-subtle bg-surface-card p-5">
      <h2 id="activity-intel-heading" className="mt-0 mb-1 text-base font-bold text-text-primary">
        Activity Intelligence &amp; Talk KPI Workspace
      </h2>
      <p className="mt-0 mb-4 text-xs text-text-muted">
        Evaluates Bigin/CRM Audit Logs with 15-minute burst-deduplicated Call/Event/Visit Talk KPIs, optional Schedule readiness, multi-sheet Excel workbooks, and A3 Landscape PDF briefings.
      </p>

      <UnderstandableErrorSummary error={apiError} />
      {notice ? <AlertBanner tone="success" title={notice} /> : null}

      <div className="grid grid-cols-1 gap-3 md:grid-cols-2 lg:grid-cols-4">
        <AccessibleField id="act-audit-file" label="Audit Log Export (.csv / .xlsx)" required>
          {(aria) => (
            <input
              {...aria}
              type="file"
              accept=".csv,.xlsx"
              onChange={(e) => setAuditFile(e.target.files?.[0] ?? null)}
              className="block w-full rounded-lg border border-border-subtle bg-surface-canvas px-2.5 py-2 text-xs"
            />
          )}
        </AccessibleField>
        <AccessibleField id="act-schedule-file" label="Optional Schedule Export (.csv / .xlsx)">
          {(aria) => (
            <input
              {...aria}
              type="file"
              accept=".csv,.xlsx"
              onChange={(e) => setScheduleFile(e.target.files?.[0] ?? null)}
              className="block w-full rounded-lg border border-border-subtle bg-surface-canvas px-2.5 py-2 text-xs"
            />
          )}
        </AccessibleField>
        <AccessibleField id="act-start" label="Activity Start Date" required>
          {(aria) => <Input {...aria} type="date" value={activityStart} onChange={(e) => setActivityStart(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="act-days" label="Activity Days (1-366)" required>
          {(aria) => (
            <Input
              {...aria}
              type="number"
              min={1}
              max={366}
              value={String(activityDays)}
              onChange={(e) => setActivityDays(Math.max(1, Number(e.target.value) || 7))}
            />
          )}
        </AccessibleField>
        <AccessibleField id="act-plan-start" label="Planning Window Start" required>
          {(aria) => <Input {...aria} type="date" value={planningStart} onChange={(e) => setPlanningStart(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="act-plan-end" label="Planning Window End" required>
          {(aria) => <Input {...aria} type="date" value={planningEnd} onChange={(e) => setPlanningEnd(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="act-threshold" label="Low-Activity Threshold">
          {(aria) => (
            <Input
              {...aria}
              type="number"
              min={0}
              max={500}
              value={String(lowThreshold)}
              onChange={(e) => setLowThreshold(Math.max(0, Number(e.target.value) || 0))}
            />
          )}
        </AccessibleField>
        <AccessibleField id="act-excluded" label="Excluded Done By Actors">
          {(aria) => (
            <Input
              {...aria}
              type="text"
              placeholder="Comma-separated names"
              value={excludedRaw}
              onChange={(e) => setExcludedRaw(e.target.value)}
            />
          )}
        </AccessibleField>
      </div>

      <label className="mt-3 inline-flex cursor-pointer items-center gap-2 text-xs text-text-primary">
        <input type="checkbox" checked={planConfirmed} onChange={(e) => setPlanConfirmed(e.target.checked)} />
        Confirm optional schedule export covers all open Tasks / Events for the planning window
      </label>

      <div className="mt-4 flex flex-wrap gap-2.5">
        <Button variant="primary" disabled={busy !== null} onClick={() => void handleAnalyze()}>
          {busy === 'analyze' ? 'Analyzing Audit Logs...' : 'Analyze Activity & Talk KPI'}
        </Button>
        <Button disabled={busy !== null} onClick={() => void handleExport('xlsx')}>
          {busy === 'xlsx' ? 'Exporting Workbook...' : 'Export Multi-Sheet Excel (.xlsx)'}
        </Button>
        <Button disabled={busy !== null} onClick={() => void handleExport('pdf')}>
          {busy === 'pdf' ? 'Exporting PDF...' : 'Export All People A3 PDF (.pdf)'}
        </Button>
      </div>

      {report ? (
        <div className="mt-5 flex flex-col gap-5">
          <ActivityPeopleOverview report={report} selectedPerson={selectedPerson} onSelectPerson={setSelectedPerson} />
          <ActivityActorDetailView
            report={report}
            selectedActor={selectedActor}
            busy={busy}
            onExportPersonPdf={(name) => void handleExport('pdf', name)}
          />
        </div>
      ) : null}
    </section>
  );
}
