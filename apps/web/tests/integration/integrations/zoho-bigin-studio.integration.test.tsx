import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { CrmIntelligenceStudio } from '@/features/reporting/crm-intelligence/components/crm-intelligence-studio';

const connectedStatus = {
  isEnabled: true,
  isConnected: true,
  status: 'Connected',
  dataCenter: 'Us',
  orgName: 'EduQuest Bigin',
  orgTimeZone: 'Asia/Manila',
  licenseEdition: 'Express',
  connectedZohoEmail: 'admin@bigin.edu',
  connectedProfileName: 'Administrator',
  isAdminProfile: true,
  supportsIfModifiedSince: true,
  grantedScopes: ['ZohoBigin.modules.tasks.READ'],
  connectedAtUtc: '2026-12-31T00:00:00Z',
  lastPreflightAtUtc: '2026-12-31T00:00:00Z',
  lastActivitySyncAtUtc: '2026-12-31T01:00:00Z',
  lastDeletedSyncAtUtc: null,
  lastCountReconcileAtUtc: null,
  lastErrorCode: null,
  lastErrorMessage: null,
  cachedTasksCount: 5,
  cachedEventsCount: 2,
  cachedCallsCount: 9,
  cachedNotesCount: 1,
  auditEventsCount: 30,
  pipelinesCacheCount: 4,
  contactsCacheCount: 6,
  preflightSummaryJson: null,
  lastSyncSummaryJson: null,
  oAuthRedirectConfigured: true,
  requiredReadScopes: ['ZohoBigin.modules.tasks.READ']
};

describe('Zoho Bigin CRM Studio Integration (IT-045 .. IT-050)', () => {
  const fetchMock = vi.fn();

  beforeEach(() => {
    fetchMock.mockReset();
    vi.stubGlobal('fetch', fetchMock);
    window.history.replaceState({}, '', '/reporting/crm-intelligence');
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  const jsonResponse = (data: unknown, status = 200) =>
    new Response(JSON.stringify(data), { status, headers: { 'Content-Type': 'application/json' } });

  it('IT-045: loads /status on mount and auto-selects Zoho Bigin Live API on Tab 1', async () => {
    fetchMock.mockResolvedValue(jsonResponse(connectedStatus));
    render(<CrmIntelligenceStudio />);
    await waitFor(() => expect(screen.getByText(/Admin Verified/i)).toBeTruthy());
    await waitFor(() => {
      const liveRadio = screen.getByRole('radio', { name: /Zoho Bigin Live API Gateway/i }) as HTMLInputElement;
      expect(liveRadio.checked).toBe(true);
    });
    expect(screen.queryByLabelText(/CRM Tasks Export/i)).toBeNull();
  });

  it('IT-046: completes OAuth callback query params (?code=&state=) and cleans URL', async () => {
    window.history.replaceState({}, '', '/reporting/crm-intelligence?code=oauth-xyz&state=Us:999');
    sessionStorage.setItem('eq_zbigin_oauth_state', 'Us:999');
    sessionStorage.setItem('eq_zbigin_oauth_dc', 'Us');
    fetchMock.mockResolvedValue(jsonResponse(connectedStatus));

    render(<CrmIntelligenceStudio />);
    await waitFor(() => expect(screen.getByText(/Connected Zoho Bigin/i)).toBeTruthy());
    expect(window.location.search).toBe('');
    expect(fetchMock).toHaveBeenCalledWith(
      '/api/v1/integrations/zoho-bigin/connect',
      expect.objectContaining({ method: 'POST' })
    );
  });

  it('IT-047: Sync Now posts /sync and refreshes cached counts from /status', async () => {
    fetchMock
      .mockResolvedValueOnce(jsonResponse(connectedStatus))
      .mockResolvedValueOnce(jsonResponse({
        succeeded: true, durationMs: 120, apiCallsUsed: 6, pipelinesSynced: 1, contactsSynced: 1,
        accountsSynced: 1, usersSynced: 1, activeActivitiesUpserted: 7, deletedRecordsProcessed: 0,
        auditEventsAppended: 4, countDriftSummary: 'Tasks: 7/7', errorMessage: null, completedAtUtc: '2026-12-31T02:00:00Z'
      }))
      .mockResolvedValueOnce(jsonResponse({ ...connectedStatus, cachedTasksCount: 7, auditEventsCount: 34 }));

    render(<CrmIntelligenceStudio />);
    await waitFor(() => expect(screen.getByRole('button', { name: /^Sync Now$/i })).toBeTruthy());
    fireEvent.click(screen.getByRole('button', { name: /^Sync Now$/i }));
    await waitFor(() => expect(screen.getByText(/Zoho Bigin synced in 120ms/i)).toBeTruthy());
    expect(screen.getByText(/34 rows/i)).toBeTruthy();
  });

  it('IT-048: Tab 1 Analyze Live Bigin Tasks posts useZohoBiginLive=true with zero file upload', async () => {
    fetchMock
      .mockResolvedValueOnce(jsonResponse(connectedStatus))
      .mockResolvedValueOnce(jsonResponse({
        sourceLabel: 'Zoho Bigin Live API', startDate: '2026-12-31', endDate: '2027-01-06',
        windowLabel: '31 Dec 2026 - 06 Jan 2027', upcomingPlansCount: 1, taskOwnerCount: 1,
        plannedDateCount: 1, reviewItemCount: 0,
        sourceSummary: { totalSourceRows: 1, includedRows: 1, outsideWindowRows: 0, closedRows: 0, unknownStatusRows: 0, invalidDateRows: 0, blankOwnerRows: 0, excludedOwnerRows: 0, duplicateIdRows: 0 },
        ownerSections: [{ taskOwner: 'Ana Reyes', planCount: 1, distinctDateCount: 1, firstDate: '2027-01-02', lastDate: '2027-01-02', dateSpanLabel: '02 Jan - 02 Jan', items: [{ dueDate: '2027-01-02', dueDateLabel: 'Sat, 02 Jan', itineraryType: 'Visit', subject: 'School Visit', relatedTo: 'Metro High', contactName: 'Cruz', priority: 'High', status: 'Not Started', notes: '' }] }],
        sourceChecks: [], generatedAtUtc: '2026-12-31T02:00:00Z',
        discoveredActors: [{ crmName: 'Ana Reyes', isIncluded: true, purposeTag: 'Weekly Itinerary Briefing', matchedEmployeeId: null, employeeBusinessId: null, matchedWorkEmail: 'ana@eduquest.internal', departmentName: null, hasGoogleChatIdentity: false, metricCount: 1 }]
      }));

    render(<CrmIntelligenceStudio />);
    await waitFor(() => expect(screen.getByRole('button', { name: /Analyze Live Bigin Tasks/i })).toBeTruthy());
    fireEvent.click(screen.getByRole('button', { name: /Analyze Live Bigin Tasks/i }));
    await waitFor(() => expect(screen.getByText(/School Visit/i)).toBeTruthy());
    const analyzeCall = fetchMock.mock.calls.find(([u]) => String(u).includes('/upcoming-itineraries/analyze'));
    const raw1 = JSON.parse(String(analyzeCall?.[1]?.body));
    const body1 = typeof raw1 === 'string' ? JSON.parse(raw1) : raw1;
    expect(body1.useZohoBiginLive).toBe(true);
  });

  it('IT-049: Tab 2 Analyze Live Bigin Activity posts useZohoBiginLive=true and planCompleteConfirmed=true', async () => {
    fetchMock
      .mockResolvedValueOnce(jsonResponse(connectedStatus))
      .mockResolvedValueOnce(jsonResponse({
        auditSourceLabel: 'Zoho Bigin GET-Only Audit Ledger', scheduleSourceLabel: 'Live Schedule',
        planProvided: true, planCompleteConfirmed: true, activityStart: '2026-12-25', activityEnd: '2026-12-31',
        activityDays: 7, planningStart: '2027-01-01', planningEnd: '2027-01-07', gapStart: '2027-01-04',
        lowThreshold: 2, targetStageLabel: 'FULL', originalAuditRows: 3, excludedAuditRows: 0, analyzedAuditRows: 3,
        unattributedAuditRows: 0, excludedPlanRows: 0, peopleAnalyzedCount: 1, periodLoggedActionsCount: 3,
        periodActivityChangesCount: 3, totalDistinctTalkKpiCount: 2, peopleToReviewCount: 0,
        actors: [{ personName: 'Ana Reyes', allSourceEvents: 3, periodEvents: 3, activityChanges: 3, distinctTalkKpi: 2, meetingEvents: 1, callEvents: 1, taskEvents: 1, noteEvents: 0, emailEvents: 0, pipelineEvents: 0, otherEvents: 0, addedCount: 3, updatedCount: 0, deletedCount: 0, repeatExtras: 0, adminExportEvents: 0, activeDatesCount: 1, distinctRecordsCount: 3, distinctAccountsCount: 1, latestEditLabel: '30 Dec 2026 10:00', activityReviewStatus: 'Activity edits recorded', talkKpiStatus: 'Distinct Talk KPI interactions recorded', planningReviewStatus: 'Planned entries recorded', plannedCount: 1, plannedMeetings: 0, plannedVisits: 1, plannedCalls: 0, plannedTasks: 0, plannedOther: 0, plannedDatesCount: 1, plannedLateWindowCount: 1, latestPlanLabel: '05 Jan 2027' }],
        periodEvents: [], qualifiedPlans: [], dataChecks: [], generatedAtUtc: '2026-12-31T02:00:00Z',
        discoveredActors: [{ crmName: 'Ana Reyes', isIncluded: true, purposeTag: 'Talk KPI Review', matchedEmployeeId: null, employeeBusinessId: null, matchedWorkEmail: null, departmentName: null, hasGoogleChatIdentity: false, metricCount: 3 }]
      }));

    render(<CrmIntelligenceStudio />);
    await waitFor(() => expect(screen.getByText(/Admin Verified/i)).toBeTruthy());
    fireEvent.click(screen.getByRole('tab', { name: /Activity Intelligence/i }));
    fireEvent.click(screen.getByRole('button', { name: /Analyze Live Bigin Activity & Talk KPI/i }));
    await waitFor(() => expect(screen.getAllByText(/Ana Reyes/i).length).toBeGreaterThan(0));
    const analyzeCall = fetchMock.mock.calls.find(([u]) => String(u).includes('/activity-logs/analyze'));
    const raw2 = JSON.parse(String(analyzeCall?.[1]?.body));
    const callBody = typeof raw2 === 'string' ? JSON.parse(raw2) : raw2;
    expect(callBody.useZohoBiginLive).toBe(true);
    expect(callBody.planCompleteConfirmed).toBe(true);
  });

  it('IT-050: Forward Modal in Live mode defaults schedule sourceKind to ZohoBiginLiveApi', async () => {
    fetchMock.mockImplementation((url: string) => {
      if (url.includes('/zoho-bigin/status')) return Promise.resolve(jsonResponse(connectedStatus));
      if (url.includes('/google-chat/status')) return Promise.resolve(jsonResponse({ isConnected: true }));
      if (url.includes('/google-chat/spaces')) return Promise.resolve(jsonResponse({ spaces: [] }));
      return Promise.resolve(jsonResponse({ items: [] }));
    });

    render(<CrmIntelligenceStudio />);
    await waitFor(() => {
      const btn = screen.getByRole('button', { name: /Forward \/ Schedule to Google Chat/i }) as HTMLButtonElement;
      expect(btn.disabled).toBe(false);
    });
    fireEvent.click(screen.getByRole('button', { name: /Forward \/ Schedule to Google Chat/i }));
    await waitFor(() => expect(screen.getByLabelText(/Create Automated Time-Frame Schedule/i)).toBeTruthy());
    fireEvent.click(screen.getByLabelText(/Create Automated Time-Frame Schedule/i));
    const liveSchedRadio = screen.getByRole('radio', { name: /Pull Live Data from Zoho Bigin API Gateway/i }) as HTMLInputElement;
    expect(liveSchedRadio.checked).toBe(true);
  });
});
