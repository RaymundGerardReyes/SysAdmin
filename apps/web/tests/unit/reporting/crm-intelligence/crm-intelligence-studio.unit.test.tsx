import { describe, expect, it, vi, beforeEach } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { CrmIntelligenceStudio } from '@/features/reporting/crm-intelligence/components/crm-intelligence-studio';
import * as crmClient from '@/features/reporting/crm-intelligence/api/crm-intelligence.client';
import * as distClient from '@/features/reporting/crm-intelligence/api/crm-distribution.client';
import * as gchatClient from '@/features/integrations/google-chat/api/google-chat-inbox.client';

vi.mock('@/features/reporting/crm-intelligence/api/crm-intelligence.client', async () => {
  const actual = await vi.importActual<typeof crmClient>(
    '@/features/reporting/crm-intelligence/api/crm-intelligence.client'
  );
  return {
    ...actual,
    readFileAsBase64: vi.fn().mockResolvedValue('VGFzayBPd25lcg=='),
    analyzeUpcomingItineraries: vi.fn(),
    downloadUpcomingItinerariesExport: vi.fn(),
    analyzeCrmActivityLogs: vi.fn(),
    downloadCrmActivityLogsExport: vi.fn()
  };
});

vi.mock('@/features/reporting/crm-intelligence/api/crm-distribution.client', async () => {
  const actual = await vi.importActual<typeof distClient>(
    '@/features/reporting/crm-intelligence/api/crm-distribution.client'
  );
  return {
    ...actual,
    listCrmAutoSendSchedules: vi.fn().mockResolvedValue([]),
    listCrmReportDeliveries: vi.fn().mockResolvedValue([]),
    fetchDirectoryRecipients: vi.fn().mockResolvedValue([]),
    forwardCrmReportToChat: vi.fn(),
    createCrmAutoSendSchedule: vi.fn()
  };
});

vi.mock('@/features/integrations/google-chat/api/google-chat-inbox.client', async () => ({
  getGoogleChatStatus: vi.fn(),
  listGoogleChatSpaces: vi.fn().mockResolvedValue({
    spaces: [{ spaceId: 'AAA', spaceName: 'spaces/AAA', displayName: 'Admissions Team', spaceType: 'SPACE', hasUnread: false }],
    unreadSpaceCount: 0,
    nextPageToken: null
  })
}));

describe('CrmIntelligenceStudio', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    vi.mocked(gchatClient.getGoogleChatStatus).mockResolvedValue({
      isEnabled: true, isConnected: true, status: 'Connected',
      googleEmail: 'admin@eduquest.edu.ph',
      grantedScopes: ['https://www.googleapis.com/auth/chat.messages.create'],
      connectedAtUtc: '2026-04-01T00:00:00Z', accessTokenExpiresAtUtc: null
    });
  });

  it('analyzes Upcoming Itineraries, toggles People & Purpose Filter Matrix, and omits Task Id', async () => {
    vi.mocked(crmClient.analyzeUpcomingItineraries).mockResolvedValue({
      sourceLabel: 'bigin-tasks.csv', startDate: '2026-04-13', endDate: '2026-04-19',
      windowLabel: '13 Apr 2026 - 19 Apr 2026', upcomingPlansCount: 1, taskOwnerCount: 1,
      plannedDateCount: 1, reviewItemCount: 0,
      sourceSummary: {
        totalSourceRows: 2, includedRows: 1, outsideWindowRows: 0, closedRows: 0,
        unknownStatusRows: 0, invalidDateRows: 0, blankOwnerRows: 0, excludedOwnerRows: 1, duplicateIdRows: 0
      },
      ownerSections: [{
        taskOwner: 'Alice Tan', planCount: 1, distinctDateCount: 1,
        firstDate: '2026-04-15', lastDate: '2026-04-15', dateSpanLabel: '15 Apr - 15 Apr',
        items: [{
          dueDate: '2026-04-15', dueDateLabel: 'Wed, 15 Apr', itineraryType: 'Visit',
          subject: 'School visit at Metro Academy', relatedTo: 'Metro Academy',
          contactName: 'Principal Reyes', priority: 'High', status: 'Scheduled', notes: 'Bring deck'
        }]
      }],
      sourceChecks: [], generatedAtUtc: '2026-04-13T00:00:00Z',
      discoveredActors: [
        {
          crmName: 'Alice Tan', isIncluded: true, purposeTag: 'Weekly Itinerary Briefing',
          matchedEmployeeId: '11111111-1111-4111-8111-111111111111', employeeBusinessId: 'EMP-00012',
          matchedWorkEmail: 'alice@eduquest.edu.ph', departmentName: 'Admissions',
          hasGoogleChatIdentity: true, metricCount: 1
        },
        {
          crmName: 'Bob Cruz', isIncluded: false, purposeTag: 'Excluded: Executive / Non-Quota',
          matchedEmployeeId: null, employeeBusinessId: null, matchedWorkEmail: null,
          departmentName: null, hasGoogleChatIdentity: false, metricCount: 1
        }
      ]
    });

    render(<CrmIntelligenceStudio />);
    const fileInput = screen.getByLabelText(/CRM Tasks Export/i);
    fireEvent.change(fileInput, {
      target: { files: [new File(['Task Owner,Subject,Due Date,Status'], 'bigin-tasks.csv', { type: 'text/csv' })] }
    });
    fireEvent.click(screen.getByRole('button', { name: /Analyze Upcoming Itineraries/i }));

    await waitFor(() => {
      expect(screen.getByText('School visit at Metro Academy')).toBeTruthy();
      expect(screen.getByText('EMP-00012')).toBeTruthy();
      expect(screen.getByText('Chat Ready')).toBeTruthy();
    });
    expect(screen.queryByText('Task Id')).toBeNull();

    fireEvent.click(screen.getByLabelText('Include Bob Cruz'));
    fireEvent.click(screen.getByRole('button', { name: /Apply Filter & Recalculate/i }));
    await waitFor(() => {
      expect(crmClient.analyzeUpcomingItineraries).toHaveBeenLastCalledWith(
        expect.objectContaining({ includedOwners: expect.arrayContaining(['Alice Tan', 'Bob Cruz']) })
      );
    });
  });

  it('switches to Activity Intelligence and Auto-Send Schedules tabs cleanly', async () => {
    vi.mocked(crmClient.analyzeCrmActivityLogs).mockResolvedValue({
      auditSourceLabel: 'audit.csv', scheduleSourceLabel: null, planProvided: false, planCompleteConfirmed: false,
      activityStart: '2026-10-12', activityEnd: '2026-10-18', activityDays: 7,
      planningStart: '2026-10-19', planningEnd: '2026-10-25', gapStart: '2026-10-22', lowThreshold: 2,
      targetStageLabel: 'INITIAL 30-DAY STAGE | POLICY REFERENCE: 70% OF 24 PER 7 DAYS = 16.8 (~17) | SELECTED PERIOD: 7 DAY(S)',
      originalAuditRows: 3, excludedAuditRows: 0, analyzedAuditRows: 3, unattributedAuditRows: 0, excludedPlanRows: 0,
      peopleAnalyzedCount: 1, periodLoggedActionsCount: 3, periodActivityChangesCount: 3,
      totalDistinctTalkKpiCount: 2, peopleToReviewCount: 0,
      actors: [{
        personName: 'Clarence Lim', allSourceEvents: 3, periodEvents: 3, activityChanges: 3, distinctTalkKpi: 2,
        meetingEvents: 1, callEvents: 2, taskEvents: 0, noteEvents: 0, emailEvents: 0, pipelineEvents: 0, otherEvents: 0,
        addedCount: 2, updatedCount: 1, deletedCount: 0, repeatExtras: 0, adminExportEvents: 0,
        activeDatesCount: 1, distinctRecordsCount: 2, distinctAccountsCount: 1, latestEditLabel: '12 Oct 2026 10:12',
        activityReviewStatus: 'Activity edits recorded', talkKpiStatus: 'Distinct Talk KPI interactions recorded',
        planningReviewStatus: 'No schedule source supplied', plannedCount: 0, plannedMeetings: 0, plannedVisits: 0,
        plannedCalls: 0, plannedTasks: 0, plannedOther: 0, plannedDatesCount: 0, plannedLateWindowCount: 0, latestPlanLabel: null
      }],
      periodEvents: [{
        sourceRow: 2, doneBy: 'Clarence Lim', auditedTimeLabel: '12 Oct 2026 09:00',
        action: 'Added', actionGroup: 'Added', module: 'Calls', activityGroup: 'Call',
        recordName: 'Intro Call', relatedModule: 'Accounts', relatedName: 'Alpha School',
        accountName: 'Alpha School', pipeline: 'Main', isCoreActivity: true, isRepeatExtra: false,
        talkKpiStatus: 'COUNTED - first eligible Call/Event/Visit row in 15-minute KPI burst'
      }],
      qualifiedPlans: [], dataChecks: [], generatedAtUtc: '2026-10-18T00:00:00Z', discoveredActors: []
    });
    vi.mocked(crmClient.downloadCrmActivityLogsExport).mockResolvedValue({
      fileName: 'EduQuest_Activity_Dashboard_Clarence_Lim.pdf', byteLength: 4096
    });

    render(<CrmIntelligenceStudio />);
    fireEvent.click(screen.getByRole('tab', { name: /Activity Intelligence/i }));
    fireEvent.change(screen.getByLabelText(/Audit Log Export/i), {
      target: { files: [new File(['Done By,Action'], 'audit.csv', { type: 'text/csv' })] }
    });
    fireEvent.click(screen.getByRole('button', { name: /Analyze Activity & Talk KPI/i }));

    await waitFor(() => {
      expect(screen.getByText(/INITIAL 30-DAY STAGE/i)).toBeTruthy();
      expect(screen.getByText('Intro Call')).toBeTruthy();
    });

    fireEvent.click(screen.getByRole('button', { name: /Export Clarence Lim A3 PDF/i }));
    await waitFor(() => {
      expect(crmClient.downloadCrmActivityLogsExport).toHaveBeenCalledWith(
        expect.objectContaining({ selectedPerson: 'Clarence Lim' }), 'pdf'
      );
    });

    fireEvent.click(screen.getByRole('tab', { name: /Auto-Send Schedules/i }));
    await waitFor(() => {
      expect(screen.getByText(/Automated Time-Frame Auto-Send Schedules/i)).toBeTruthy();
    });
  });
});
