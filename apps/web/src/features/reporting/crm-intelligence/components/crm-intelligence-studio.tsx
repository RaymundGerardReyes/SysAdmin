'use client';

import { useState } from 'react';
import { cn } from '@/lib/utils/cn';
import { ActivityIntelligencePanel } from './activity-intelligence-panel';
import { UpcomingItinerariesPanel } from './upcoming-itineraries-panel';

type StudioTab = 'itineraries' | 'activity';

export function CrmIntelligenceStudio() {
  const [activeTab, setActiveTab] = useState<StudioTab>('itineraries');

  const tabs: ReadonlyArray<{ id: StudioTab; label: string; subtitle: string }> = [
    {
      id: 'itineraries',
      label: 'Upcoming Itineraries',
      subtitle: 'Bigin Tasks -> A-Z Owner Planning View + One-Sheet XLSX / A3 PDF'
    },
    {
      id: 'activity',
      label: 'Activity Intelligence & Talk KPI',
      subtitle: 'Audit Logs + Schedule -> 15m Burst KPI + Multi-Sheet XLSX / Person PDF'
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

      <div
        id="crm-panel-itineraries"
        role="tabpanel"
        aria-labelledby="crm-tab-itineraries"
        hidden={activeTab !== 'itineraries'}
      >
        {activeTab === 'itineraries' ? <UpcomingItinerariesPanel /> : null}
      </div>

      <div
        id="crm-panel-activity"
        role="tabpanel"
        aria-labelledby="crm-tab-activity"
        hidden={activeTab !== 'activity'}
      >
        {activeTab === 'activity' ? <ActivityIntelligencePanel /> : null}
      </div>
    </div>
  );
}
