import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { ZohoBiginGatewayBar } from '@/features/integrations/zoho-bigin/components/zoho-bigin-gateway-bar';
import { ActivityIntelligencePanel } from '@/features/reporting/crm-intelligence/components/activity-intelligence-panel';
import { CrmScheduleTimingFields, type CrmScheduleTimingState } from '@/features/reporting/crm-intelligence/components/crm-schedule-timing-fields';
import { UpcomingItinerariesPanel } from '@/features/reporting/crm-intelligence/components/upcoming-itineraries-panel';

const baseTiming: CrmScheduleTimingState = {
  sourceKind: 'StagedFile',
  googleSheetId: '',
  googleSheetTabName: '',
  cadence: 'Weekly',
  daysOfWeekMask: 2,
  localSendTime: '08:00',
  ianaTimeZone: 'Asia/Manila',
  effectiveFromDate: '2026-12-31',
  effectiveUntilDate: '',
  rollingWindowDays: 7
};

describe('Zoho Bigin Frontend Regressions (RT-043 .. RT-050)', () => {
  it('RT-043: Tab 1 defaults to Manual Upload when biginConnected=false and shows file input', () => {
    render(<UpcomingItinerariesPanel biginConnected={false} />);
    expect(screen.getByLabelText(/CRM Tasks Export/i)).toBeTruthy();
  });

  it('RT-044: Tab 1 switching from Live API back to Manual Upload restores file picker & disables Forward', () => {
    render(<UpcomingItinerariesPanel biginConnected={true} />);
    expect(screen.queryByLabelText(/CRM Tasks Export/i)).toBeNull();
    fireEvent.click(screen.getByLabelText(/Upload Manual Export/i));
    expect(screen.getByLabelText(/CRM Tasks Export/i)).toBeTruthy();
    const fwdBtn = screen.getByRole('button', { name: /Forward \/ Schedule to Google Chat/i }) as HTMLButtonElement;
    expect(fwdBtn.disabled).toBe(true);
  });

  it('RT-045: Tab 2 defaults to Manual Upload when biginConnected=false with both pickers & confirm checkbox', () => {
    render(<ActivityIntelligencePanel biginConnected={false} />);
    expect(screen.getByLabelText(/^Audit Log Export/i)).toBeTruthy();
    expect(screen.getByLabelText(/^Optional Schedule Export/i)).toBeTruthy();
    expect(screen.getByLabelText(/^Confirm optional schedule export/i)).toBeTruthy();
  });

  it('RT-046: Tab 2 switching from Live API back to Manual Upload restores pickers & confirm checkbox', () => {
    render(<ActivityIntelligencePanel biginConnected={true} />);
    expect(screen.queryByLabelText(/Audit Log Export/i)).toBeNull();
    fireEvent.click(screen.getByLabelText(/Upload Manual Audit Export/i));
    expect(screen.getByLabelText(/Audit Log Export/i)).toBeTruthy();
    expect(screen.getByLabelText(/Confirm optional schedule export/i)).toBeTruthy();
  });

  it('RT-047: CrmScheduleTimingFields GoogleSheet still renders Spreadsheet ID & Tab Name inputs', () => {
    render(<CrmScheduleTimingFields state={{ ...baseTiming, sourceKind: 'GoogleSheet' }} onChange={vi.fn()} />);
    expect(screen.getByLabelText(/Google Spreadsheet ID/i)).toBeTruthy();
    expect(screen.getByLabelText(/Worksheet Tab Name/i)).toBeTruthy();
  });

  it('RT-048: CrmScheduleTimingFields StagedFile hides Google Sheet inputs', () => {
    render(<CrmScheduleTimingFields state={{ ...baseTiming, sourceKind: 'StagedFile' }} onChange={vi.fn()} />);
    expect(screen.queryByLabelText(/Google Spreadsheet ID/i)).toBeNull();
  });

  it('RT-049: CrmScheduleTimingFields ZohoBiginLiveApi hides Google Sheet inputs and checks live radio', () => {
    render(<CrmScheduleTimingFields state={{ ...baseTiming, sourceKind: 'ZohoBiginLiveApi' }} onChange={vi.fn()} />);
    expect(screen.queryByLabelText(/Google Spreadsheet ID/i)).toBeNull();
    const radio = screen.getByLabelText(/Pull Live Data from Zoho Bigin API Gateway/i) as HTMLInputElement;
    expect(radio.checked).toBe(true);
  });

  it('RT-050: ZohoBiginGatewayBar exposes Reconnect & Disconnect alongside Sync Now when connected', () => {
    render(
      <ZohoBiginGatewayBar
        status={{
          isEnabled: true, isConnected: true, status: 'Connected', dataCenter: 'Us',
          orgName: 'Org', orgTimeZone: 'Asia/Manila', licenseEdition: 'Express',
          connectedZohoEmail: 'a@b.com', connectedProfileName: 'Administrator', isAdminProfile: true,
          supportsIfModifiedSince: true, grantedScopes: [], connectedAtUtc: null, lastPreflightAtUtc: null,
          lastActivitySyncAtUtc: null, lastDeletedSyncAtUtc: null, lastCountReconcileAtUtc: null,
          lastErrorCode: null, lastErrorMessage: null, cachedTasksCount: 1, cachedEventsCount: 1,
          cachedCallsCount: 1, cachedNotesCount: 0, auditEventsCount: 5, pipelinesCacheCount: 1,
          contactsCacheCount: 1, preflightSummaryJson: null, lastSyncSummaryJson: null,
          oAuthRedirectConfigured: false, requiredReadScopes: []
        }}
        loading={false}
        onRefreshStatus={vi.fn()}
      />
    );
    expect(screen.getByRole('button', { name: /^Sync Now$/i })).toBeTruthy();
    expect(screen.getByRole('button', { name: /^Reconnect$/i })).toBeTruthy();
    expect(screen.getByRole('button', { name: /^Disconnect$/i })).toBeTruthy();
  });
});
