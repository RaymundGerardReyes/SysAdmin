'use client';

import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import type { CrmActivityReport } from '../api/crm-intelligence.types';

export interface ActivityPeopleOverviewProps {
  readonly report: CrmActivityReport;
  readonly selectedPerson: string | null;
  readonly onSelectPerson: (name: string) => void;
}

export function ActivityPeopleOverview({
  report,
  selectedPerson,
  onSelectPerson
}: ActivityPeopleOverviewProps) {
  const kpis = [
    { label: 'People analyzed', value: report.peopleAnalyzedCount },
    { label: 'Distinct Talk KPI', value: report.totalDistinctTalkKpiCount },
    { label: 'Activity edits', value: report.periodActivityChangesCount },
    { label: 'Period actions', value: report.periodLoggedActionsCount },
    { label: 'People to review', value: report.peopleToReviewCount }
  ];

  return (
    <>
      <div className="rounded-lg border-s-4 border-[#C29D24] bg-[#FFF9E8] px-3.5 py-2 text-xs font-semibold text-[#694A00]">
        {report.targetStageLabel}
      </div>

      <div className="grid grid-cols-2 gap-3 lg:grid-cols-5" aria-label="Company activity KPI summary">
        {kpis.map((k) => (
          <div key={k.label} className="rounded-xl border border-border-subtle border-t-4 border-t-[#7A159D] bg-surface-canvas p-3">
            <div className="text-xs font-semibold text-text-muted">{k.label}</div>
            <div className="mt-1 text-xl font-bold text-text-primary">{k.value}</div>
          </div>
        ))}
      </div>

      <div className="overflow-x-auto rounded-xl border border-border-subtle">
        <table className="w-full border-collapse text-left text-xs">
          <thead>
            <tr className="border-b border-border-subtle bg-[#F5EDF9] text-[#39164B]">
              <th scope="col" className="px-3 py-2 font-semibold">Done By</th>
              <th scope="col" className="px-3 py-2 font-semibold">Distinct Talk KPI</th>
              <th scope="col" className="px-3 py-2 font-semibold">Activity Edits</th>
              <th scope="col" className="px-3 py-2 font-semibold">Active Days</th>
              <th scope="col" className="px-3 py-2 font-semibold">Calls / Meetings</th>
              <th scope="col" className="px-3 py-2 font-semibold">Activity Signal</th>
              <th scope="col" className="px-3 py-2 font-semibold">Schedule Signal</th>
              <th scope="col" className="px-3 py-2 font-semibold">Inspect</th>
            </tr>
          </thead>
          <tbody>
            {report.actors.map((actor) => {
              const isSelected = actor.personName === selectedPerson;
              return (
                <tr
                  key={actor.personName}
                  className={isSelected ? 'border-b border-border-subtle bg-[#F5EDF9]/50' : 'border-b border-border-subtle/50'}
                >
                  <td className="px-3 py-2 font-semibold">{actor.personName}</td>
                  <td className="px-3 py-2 font-bold text-[#7A159D]">{actor.distinctTalkKpi}</td>
                  <td className="px-3 py-2">{actor.activityChanges}</td>
                  <td className="px-3 py-2">{actor.activeDatesCount}</td>
                  <td className="px-3 py-2">{actor.callEvents} / {actor.meetingEvents}</td>
                  <td className="px-3 py-2">
                    <Badge tone={actor.activityChanges > report.lowThreshold ? 'success' : 'warning'}>
                      {actor.activityReviewStatus}
                    </Badge>
                  </td>
                  <td className="px-3 py-2 text-text-muted">{actor.planningReviewStatus}</td>
                  <td className="px-3 py-2">
                    <Button variant={isSelected ? 'primary' : 'secondary'} onClick={() => onSelectPerson(actor.personName)}>
                      {isSelected ? 'Viewing' : 'Inspect'}
                    </Button>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </>
  );
}
