'use client';

import { Badge, type BadgeTone } from '@/components/ui/badge';
import type { UpcomingItinerariesReport } from '../api/crm-intelligence.types';

function typeTone(kind: string): BadgeTone {
  switch (kind.toLowerCase()) {
    case 'visit':
    case 'presentation / orientation':
      return 'accent';
    case 'meeting':
      return 'info';
    case 'call':
      return 'warning';
    case 'field transaction':
      return 'success';
    default:
      return 'neutral';
  }
}

function priorityTone(priority: string): BadgeTone {
  const p = priority.toLowerCase();
  if (['highest', 'high', 'urgent', 'critical'].includes(p)) return 'danger';
  if (['medium', 'normal'].includes(p)) return 'warning';
  return 'neutral';
}

function statusTone(status: string): BadgeTone {
  const s = status.toLowerCase();
  if (['in progress', 'active', 'scheduled', 'planned'].includes(s)) return 'success';
  if (['pending', 'deferred', 'waiting'].includes(s)) return 'warning';
  return 'neutral';
}

export function UpcomingItinerariesResults({ report }: { readonly report: UpcomingItinerariesReport }) {
  const s = report.sourceSummary;
  const kpis = [
    { label: 'Upcoming plans', value: report.upcomingPlansCount, note: 'Eligible rows in window' },
    { label: 'Task owners', value: report.taskOwnerCount, note: 'Sorted A-Z' },
    { label: 'Planned dates', value: report.plannedDateCount, note: 'Distinct Due Dates' },
    {
      label: 'Review items',
      value: report.reviewItemCount,
      note: report.reviewItemCount > 0 ? 'See source review below' : 'No blocking source flags'
    }
  ];

  return (
    <div className="mt-5 flex flex-col gap-5">
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4" aria-label="Upcoming itinerary metrics">
        {kpis.map((k) => (
          <div
            key={k.label}
            className="rounded-xl border border-border-subtle border-t-4 border-t-[#7A159D] bg-surface-card p-3.5 shadow-xs"
          >
            <div className="text-xs font-semibold text-text-muted">{k.label}</div>
            <div className="mt-1 text-2xl font-bold text-text-primary">{k.value}</div>
            <div className="mt-0.5 text-xs text-text-muted">{k.note}</div>
          </div>
        ))}
      </div>

      <p className="m-0 rounded-lg border-s-4 border-[#7A159D] bg-[#F5EDF9] px-3.5 py-2 text-xs text-[#39164B]">
        Window: <strong>{report.windowLabel}</strong> · Source: <strong>{report.sourceLabel}</strong> · Task Id and
        audit metadata are intentionally omitted from itinerary rows.
      </p>

      {report.ownerSections.length === 0 ? (
        <div className="rounded-xl border border-border-subtle bg-surface-muted p-6 text-center text-sm text-text-muted">
          No open/active itinerary tasks were found between {report.windowLabel}.
        </div>
      ) : (
        report.ownerSections.map((sec) => (
          <section key={sec.taskOwner} className="overflow-hidden rounded-xl border border-border-subtle bg-surface-card">
            <header className="flex flex-wrap items-center justify-between gap-2 border-b-2 border-[#C29D24] bg-[#7A159D] px-4 py-2.5 text-white">
              <h3 className="m-0 text-sm font-bold">{sec.taskOwner}</h3>
              <div className="flex flex-wrap gap-3 text-xs font-semibold text-[#FFF9E8]">
                <span>{sec.planCount} {sec.planCount === 1 ? 'plan' : 'plans'}</span>
                <span>{sec.distinctDateCount} {sec.distinctDateCount === 1 ? 'date' : 'dates'}</span>
                <span>{sec.dateSpanLabel}</span>
              </div>
            </header>
            <div className="overflow-x-auto">
              <table className="w-full border-collapse text-left text-xs">
                <thead>
                  <tr className="border-b border-border-subtle bg-[#F5EDF9] text-[#39164B]">
                    <th scope="col" className="px-3 py-2 font-semibold">Due date</th>
                    <th scope="col" className="px-3 py-2 font-semibold">Type</th>
                    <th scope="col" className="px-3 py-2 font-semibold">Subject</th>
                    <th scope="col" className="px-3 py-2 font-semibold">Related to</th>
                    <th scope="col" className="px-3 py-2 font-semibold">Contact</th>
                    <th scope="col" className="px-3 py-2 font-semibold">Priority</th>
                    <th scope="col" className="px-3 py-2 font-semibold">Status</th>
                    <th scope="col" className="px-3 py-2 font-semibold">Notes</th>
                  </tr>
                </thead>
                <tbody>
                  {sec.items.map((item, idx) => (
                    <tr key={`${sec.taskOwner}-${idx}`} className="border-b border-border-subtle/60 align-top">
                      <td className="px-3 py-2 font-semibold whitespace-nowrap">{item.dueDateLabel}</td>
                      <td className="px-3 py-2"><Badge tone={typeTone(item.itineraryType)}>{item.itineraryType}</Badge></td>
                      <td className="px-3 py-2 font-semibold">{item.subject}</td>
                      <td className="px-3 py-2">{item.relatedTo || '—'}</td>
                      <td className="px-3 py-2">{item.contactName || '—'}</td>
                      <td className="px-3 py-2">{item.priority ? <Badge tone={priorityTone(item.priority)}>{item.priority}</Badge> : '—'}</td>
                      <td className="px-3 py-2"><Badge tone={statusTone(item.status)}>{item.status}</Badge></td>
                      <td className="px-3 py-2 text-text-muted">{item.notes || '—'}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        ))
      )}

      <section className="rounded-xl border border-border-subtle border-t-4 border-t-[#C29D24] bg-surface-card p-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <h3 className="m-0 text-sm font-bold text-[#694A00]">Source review (not a performance score)</h3>
          <span className="text-xs text-text-muted">
            Source: {s.totalSourceRows} · Included: {s.includedRows} · Outside: {s.outsideWindowRows} · Closed: {s.closedRows} · Excluded owners: {s.excludedOwnerRows} · Duplicate IDs: {s.duplicateIdRows}
          </span>
        </div>
        {report.sourceChecks.length === 0 ? (
          <p className="mt-2 mb-0 text-xs font-semibold text-status-success">No source-review items were generated.</p>
        ) : (
          <div className="mt-3 overflow-x-auto">
            <table className="w-full border-collapse text-left text-xs">
              <thead>
                <tr className="border-b border-border-subtle bg-surface-muted">
                  <th scope="col" className="px-2.5 py-1.5 font-semibold">Row</th>
                  <th scope="col" className="px-2.5 py-1.5 font-semibold">Task owner</th>
                  <th scope="col" className="px-2.5 py-1.5 font-semibold">Check</th>
                  <th scope="col" className="px-2.5 py-1.5 font-semibold">Value / note</th>
                  <th scope="col" className="px-2.5 py-1.5 font-semibold">Recommended action</th>
                </tr>
              </thead>
              <tbody>
                {report.sourceChecks.map((chk, idx) => (
                  <tr key={`${chk.sourceRow}-${chk.checkName}-${idx}`} className="border-b border-border-subtle/50">
                    <td className="px-2.5 py-1.5 font-mono">{chk.sourceRow}</td>
                    <td className="px-2.5 py-1.5">{chk.taskOwner || '(Blank)'}</td>
                    <td className="px-2.5 py-1.5 font-semibold">{chk.checkName}</td>
                    <td className="px-2.5 py-1.5">{chk.sourceValueOrNote}</td>
                    <td className="px-2.5 py-1.5 text-text-muted">{chk.recommendedAction}</td>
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
