'use client';

import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import type { CrmActivityReport, CrmActorSummary } from '../api/crm-intelligence.types';

export interface ActivityActorDetailViewProps {
  readonly report: CrmActivityReport;
  readonly selectedActor: CrmActorSummary | null;
  readonly busy: string | null;
  readonly onExportPersonPdf: (personName: string) => void;
}

export function ActivityActorDetailView({
  report,
  selectedActor,
  busy,
  onExportPersonPdf
}: ActivityActorDetailViewProps) {
  const actorEvents = selectedActor
    ? report.periodEvents.filter((e) => e.doneBy.toLowerCase() === selectedActor.personName.toLowerCase())
    : [];

  return (
    <div className="mt-5 flex flex-col gap-5">
      {selectedActor ? (
        <section className="overflow-hidden rounded-xl border border-border-subtle bg-surface-card">
          <header className="flex flex-wrap items-center justify-between gap-3 border-b-2 border-[#C29D24] bg-[#7A159D] px-4 py-3 text-white">
            <div>
              <h3 className="m-0 text-sm font-bold">{selectedActor.personName} — Evidence &amp; Talk KPI Drill-Down</h3>
              <p className="mt-0.5 mb-0 text-xs text-[#FFF9E8]">
                Distinct Talk KPI: <strong>{selectedActor.distinctTalkKpi}</strong> · Activity Edits:{' '}
                <strong>{selectedActor.activityChanges}</strong> · Active Days: <strong>{selectedActor.activeDatesCount}</strong> ·{' '}
                {selectedActor.planningReviewStatus}
              </p>
            </div>
            <Button disabled={busy !== null} onClick={() => onExportPersonPdf(selectedActor.personName)}>
              {busy === 'person-pdf' ? 'Exporting Person PDF...' : `Export ${selectedActor.personName} A3 PDF`}
            </Button>
          </header>

          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-left text-xs">
              <thead>
                <tr className="border-b border-border-subtle bg-[#F5EDF9] text-[#39164B]">
                  <th scope="col" className="px-3 py-2 font-semibold">Row</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Audited time</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Action</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Module</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Record name</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Related / Account</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Talk KPI Status</th>
                </tr>
              </thead>
              <tbody>
                {actorEvents.slice(0, 120).map((ev, idx) => (
                  <tr key={`${ev.sourceRow}-${idx}`} className="border-b border-border-subtle/50 align-top">
                    <td className="px-3 py-2 font-mono">{ev.sourceRow}</td>
                    <td className="px-3 py-2 whitespace-nowrap">{ev.auditedTimeLabel}</td>
                    <td className="px-3 py-2">
                      <Badge tone={ev.actionGroup === 'Added' ? 'success' : ev.actionGroup === 'Admin / export' ? 'warning' : 'neutral'}>
                        {ev.action}
                      </Badge>
                    </td>
                    <td className="px-3 py-2">{ev.module}</td>
                    <td className="px-3 py-2 font-semibold">{ev.recordName || '—'}</td>
                    <td className="px-3 py-2 text-text-muted">{ev.relatedName || ev.accountName || '—'}</td>
                    <td className="px-3 py-2">
                      {ev.talkKpiStatus.startsWith('COUNTED') ? (
                        <Badge tone="success">{ev.talkKpiStatus}</Badge>
                      ) : ev.talkKpiStatus.startsWith('NOT COUNTED') ? (
                        <Badge tone="warning">{ev.talkKpiStatus}</Badge>
                      ) : (
                        <span className="text-text-muted">—</span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
            {actorEvents.length > 120 ? (
              <p className="m-0 bg-surface-muted px-3 py-2 text-xs text-text-muted">
                Showing first 120 of {actorEvents.length} period events. Export Excel (.xlsx) for full event sheets.
              </p>
            ) : null}
          </div>
        </section>
      ) : null}

      <section className="rounded-xl border border-border-subtle border-t-4 border-t-[#C29D24] bg-surface-card p-4">
        <h3 className="mt-0 mb-2 text-sm font-bold text-[#694A00]">
          Data Checks &amp; Reconciliation ({report.dataChecks.length} notice{report.dataChecks.length === 1 ? '' : 's'})
        </h3>
        <p className="mt-0 mb-3 text-xs text-text-muted">
          Source audit rows: {report.originalAuditRows} · Excluded: {report.excludedAuditRows} · Analyzed:{' '}
          {report.analyzedAuditRows} · Unattributed: {report.unattributedAuditRows} · Excluded schedule rows:{' '}
          {report.excludedPlanRows}
        </p>
        {report.dataChecks.length === 0 ? (
          <p className="m-0 text-xs font-semibold text-status-success">No data-quality notices were generated.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full border-collapse text-left text-xs">
              <thead>
                <tr className="border-b border-border-subtle bg-surface-muted">
                  <th scope="col" className="px-2.5 py-1.5 font-semibold">Source</th>
                  <th scope="col" className="px-2.5 py-1.5 font-semibold">Row</th>
                  <th scope="col" className="px-2.5 py-1.5 font-semibold">Field</th>
                  <th scope="col" className="px-2.5 py-1.5 font-semibold">Issue</th>
                  <th scope="col" className="px-2.5 py-1.5 font-semibold">Handling</th>
                </tr>
              </thead>
              <tbody>
                {report.dataChecks.slice(0, 80).map((chk, idx) => (
                  <tr key={`${chk.source}-${chk.recordNumber}-${idx}`} className="border-b border-border-subtle/50">
                    <td className="px-2.5 py-1.5">{chk.source}</td>
                    <td className="px-2.5 py-1.5 font-mono">{chk.recordNumber || '—'}</td>
                    <td className="px-2.5 py-1.5">{chk.field}</td>
                    <td className="px-2.5 py-1.5 font-semibold">{chk.whatNeedsReview}</td>
                    <td className="px-2.5 py-1.5 text-text-muted">{chk.suggestedNextStep}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
