'use client';

import { useCallback, useEffect, useState } from 'react';
import { AlertBanner } from '@/components/ui/alert-banner';
import { cn } from '@/lib/utils/cn';
import {
  connectZohoBigin,
  getZohoBiginStatus
} from '@/features/integrations/zoho-bigin/api/zoho-bigin.client';
import type {
  ZohoBiginDataCenter,
  ZohoBiginStatus
} from '@/features/integrations/zoho-bigin/api/zoho-bigin.types';
import { ZohoBiginGatewayBar } from '@/features/integrations/zoho-bigin/components/zoho-bigin-gateway-bar';
import { ActivityIntelligencePanel } from './activity-intelligence-panel';
import { CrmAutoSendSchedulesPanel } from './crm-autosend-schedules-panel';
import { UpcomingItinerariesPanel } from './upcoming-itineraries-panel';

type StudioTab = 'itineraries' | 'activity' | 'schedules';

export function CrmIntelligenceStudio() {
  const [activeTab, setActiveTab] = useState<StudioTab>('itineraries');
  const [biginStatus, setBiginStatus] = useState<ZohoBiginStatus | null>(null);
  const [biginLoading, setBiginLoading] = useState(true);
  const [oauthNotice, setOauthNotice] = useState<string | null>(null);

  const refreshBiginStatus = useCallback(async () => {
    setBiginLoading(true);
    try {
      setBiginStatus(await getZohoBiginStatus());
    } catch {
      setBiginStatus(null);
    } finally {
      setBiginLoading(false);
    }
  }, []);

  useEffect(() => {
    void (async () => {
      const params = new URLSearchParams(window.location.search);
      const code = params.get('code');
      const state = params.get('state');
      if (code && state) {
        const expectedState = sessionStorage.getItem('eq_zbigin_oauth_state');
        const dc = (sessionStorage.getItem('eq_zbigin_oauth_dc') || state.split(':')[0] || 'Us') as ZohoBiginDataCenter;
        const redirectUri = sessionStorage.getItem('eq_zbigin_oauth_redirect') || `${window.location.origin}/reporting/crm-intelligence`;
        window.history.replaceState({}, '', window.location.pathname);
        if (!expectedState || expectedState === state) {
          try {
            const connected = await connectZohoBigin({
              dataCenter: dc,
              authorizationCode: code,
              redirectUri,
              isSelfClient: false
            });
            setBiginStatus(connected);
            setBiginLoading(false);
            setOauthNotice(`Connected Zoho Bigin (${connected.orgName ?? dc}) via OAuth 2.0.`);
            return;
          } catch {
            setOauthNotice('Zoho Bigin OAuth callback failed. Open Connect Zoho Bigin to retry.');
          }
        }
      }
      await refreshBiginStatus();
    })();
  }, [refreshBiginStatus]);

  const biginConnected = Boolean(biginStatus?.isConnected);

  const tabs: ReadonlyArray<{ id: StudioTab; label: string; subtitle: string }> = [
    {
      id: 'itineraries',
      label: 'Upcoming Itineraries',
      subtitle: 'Zoho Bigin Live API / Tasks -> Per-User Filter + XLSX/CSV/PDF + Google Chat'
    },
    {
      id: 'activity',
      label: 'Activity Intelligence & Talk KPI',
      subtitle: 'GET-Only Audit Ledger + Schedule -> 15m Burst KPI + Google Chat Forward'
    },
    {
      id: 'schedules',
      label: 'Auto-Send Schedules & Deliveries',
      subtitle: 'Live Bigin API Automations + Email View-Control Audit Log'
    }
  ];

  return (
    <div className="flex flex-col gap-4">
      {oauthNotice ? <AlertBanner tone="info" title={oauthNotice} /> : null}

      <ZohoBiginGatewayBar
        status={biginStatus}
        loading={biginLoading}
        onRefreshStatus={refreshBiginStatus}
      />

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
        {activeTab === 'itineraries' ? <UpcomingItinerariesPanel biginConnected={biginConnected} /> : null}
      </div>
      <div id="crm-panel-activity" role="tabpanel" aria-labelledby="crm-tab-activity" hidden={activeTab !== 'activity'}>
        {activeTab === 'activity' ? <ActivityIntelligencePanel biginConnected={biginConnected} /> : null}
      </div>
      <div id="crm-panel-schedules" role="tabpanel" aria-labelledby="crm-tab-schedules" hidden={activeTab !== 'schedules'}>
        {activeTab === 'schedules' ? <CrmAutoSendSchedulesPanel /> : null}
      </div>
    </div>
  );
}
