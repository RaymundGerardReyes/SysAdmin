'use client';

import { useState } from 'react';
import { cn } from '@/lib/utils/cn';
import { ActivityIntelligencePanel } from './activity-intelligence-panel';
import { CrmAutoSendSchedulesPanel } from './crm-autosend-schedules-panel';
import { UpcomingItinerariesPanel } from './upcoming-itineraries-panel';

type StudioTab = 'itineraries' | 'activity' | 'schedules';

export function CrmIntelligenceStudio() {
  const [activeTab, setActiveTab] = useState<StudioTab>('itineraries');

  const tabs: ReadonlyArray<{ id: StudioTab; label: string; subtitle: string }> = [
    {
      id: 'itineraries',
      label: 'Upcoming Itineraries',
      subtitle: 'Bigin Tasks -> Per-User Filter + XLSX/CSV/PDF + Google Chat Forward'
    },
    {
      id: 'activity',
      label: 'Activity Intelligence & Talk KPI',
      subtitle: 'Audit + Schedule -> 15m Burst KPI + Per-User Filter + Google Chat Forward'
    },
    {
      id: 'schedules',
      label: 'Auto-Send Schedules & Deliveries',
      subtitle: 'IANA Time-Frame Automations + Email View-Control Audit Log'
    }
  ];

  return (
    <div className="flex flex-col gap-4">
      <div
        role="tablist"
        aria-label="CRM Intelligence workspaces"
        className="flex flex-wrap gap-2 border-b border-border-subtle pb-3"
      >
        {tabs.map((tab) => {
          const selected = activeTab === tab.id;
          return (
            <button
              key={tab.id}
              id={`crm-tab-${tab.id}`}
              type="button"
              role="tab"
              aria-selected={selected}
              aria-controls={`crm-panel-${tab.id}`}
              onClick={() => setActiveTab(tab.id)}
              className={cn(
                'flex flex-col items-start rounded-xl border px-4 py-2.5 text-left transition-colors',
                selected
                  ? 'border-[#7A159D] bg-[#7A159D] text-white shadow-xs'
                  : 'border-border-subtle bg-surface-card text-text-primary hover:bg-surface-muted'
              )}
            >
              <span className="text-sm font-bold">{tab.label}</span>
              <span className={cn('text-[11px]', selected ? 'text-[#FFF9E8]' : 'text-text-muted')}>
                {tab.subtitle}
              </span>
            </button>
          );
        })}
      </div>

      <div id="crm-panel-itineraries" role="tabpanel" aria-labelledby="crm-tab-itineraries" hidden={activeTab !== 'itineraries'}>
        {activeTab === 'itineraries' ? <UpcomingItinerariesPanel /> : null}
      </div>
      <div id="crm-panel-activity" role="tabpanel" aria-labelledby="crm-tab-activity" hidden={activeTab !== 'activity'}>
        {activeTab === 'activity' ? <ActivityIntelligencePanel /> : null}
      </div>
      <div id="crm-panel-schedules" role="tabpanel" aria-labelledby="crm-tab-schedules" hidden={activeTab !== 'schedules'}>
        {activeTab === 'schedules' ? <CrmAutoSendSchedulesPanel /> : null}
      </div>
    </div>
  );
}
