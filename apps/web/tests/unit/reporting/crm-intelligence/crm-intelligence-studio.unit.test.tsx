import { describe, expect, it, vi, beforeEach } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { CrmIntelligenceStudio } from '@/features/reporting/crm-intelligence/components/crm-intelligence-studio';
import * as crmClient from '@/features/reporting/crm-intelligence/api/crm-intelligence.client';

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

describe('CrmIntelligenceStudio', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  it('analyzes Upcoming Itineraries and renders owner sections without Task Id', async () => {
    vi.mocked(crmClient.analyzeUpcomingItineraries).mockResolvedValue({
      sourceLabel: 'bigin-tasks.csv',
      startDate: '2026-04-13',
      endDate: '2026-04-19',
      windowLabel: '13 Apr 2026 - 19 Apr 2026',
      upcomingPlansCount: 1,
      taskOwnerCount: 1,
      plannedDateCount: 1,
      reviewItemCount: 0,
      sourceSummary: {
        totalSourceRows: 1,
        includedRows: 1,
        outsideWindowRows: 0,
        closedRows: 0,
        unknownStatusRows: 0,
        invalidDateRows: 0,
        blankOwnerRows: 0,
        excludedOwnerRows: 0,
        duplicateIdRows: 0
      },
      ownerSections: [
        {
          taskOwner: 'Alice Tan',
          planCount: 1,
          distinctDateCount: 1,
          firstDate: '2026-04-15',
          lastDate: '2026-04-15',
          dateSpanLabel: '15 Apr - 15 Apr',
          items: [
            {
              dueDate: '2026-04-15',
              dueDateLabel: 'Wed, 15 Apr',
              itineraryType: 'Visit',
              subject: 'School visit at Metro Academy',
              relatedTo: 'Metro Academy',
              contactName: 'Principal Reyes',
              priority: 'High',
              status: 'Scheduled',
              notes: 'Bring deck'
            }
          ]
        }
      ],
      sourceChecks: [],
      generatedAtUtc: '2026-04-13T00:00:00Z'
    });

    render(<CrmIntelligenceStudio />);

    const fileInput = screen.getByLabelText(/CRM Tasks Export/i);
    const csvFile = new File(['Task Owner,Subject,Due Date,Status\nAlice Tan,School visit,2026-04-15,Scheduled'], 'bigin-tasks.csv', {
      type: 'text/csv'
    });
    fireEvent.change(fileInput, { target: { files: [csvFile] } });
    fireEvent.click(screen.getByRole('button', { name: /Analyze Upcoming Itineraries/i }));

    await waitFor(() => {
      expect(screen.getByText('Alice Tan')).toBeTruthy();
      expect(screen.getByText('School visit at Metro Academy')).toBeTruthy();
    });
    expect(screen.queryByText('Task Id')).toBeNull();
  });

  it('switches to Activity Intelligence tab, displays Talk KPI drill-down, and triggers selected-person PDF export', async () => {
    vi.mocked(crmClient.analyzeCrmActivityLogs).mockResolvedValue({
      auditSourceLabel: 'audit.csv',
      scheduleSourceLabel: null,
      planProvided: false,
      planCompleteConfirmed: false,
      activityStart: '2026-10-12',
      activityEnd: '2026-10-18',
      activityDays: 7,
      planningStart: '2026-10-19',
      planningEnd: '2026-10-25',
      gapStart: '2026-10-22',
      lowThreshold: 2,
      targetStageLabel: 'INITIAL 30-DAY STAGE | POLICY REFERENCE: 70% OF 24 PER 7 DAYS = 16.8 (~17) | SELECTED PERIOD: 7 DAY(S)',
      originalAuditRows: 3,
      excludedAuditRows: 0,
      analyzedAuditRows: 3,
      unattributedAuditRows: 0,
      excludedPlanRows: 0,
      peopleAnalyzedCount: 1,
      periodLoggedActionsCount: 3,
      periodActivityChangesCount: 3,
      totalDistinctTalkKpiCount: 2,
      peopleToReviewCount: 0,
      actors: [
        {
          personName: 'Clarence Lim',
          allSourceEvents: 3,
          periodEvents: 3,
          activityChanges: 3,
          distinctTalkKpi: 2,
          meetingEvents: 1,
          callEvents: 2,
          taskEvents: 0,
          noteEvents: 0,
          emailEvents: 0,
          pipelineEvents: 0,
          otherEvents: 0,
          addedCount: 2,
          updatedCount: 1,
          deletedCount: 0,
          repeatExtras: 0,
          adminExportEvents: 0,
          activeDatesCount: 1,
          distinctRecordsCount: 2,
          distinctAccountsCount: 1,
          latestEditLabel: '12 Oct 2026 10:12',
          activityReviewStatus: 'Activity edits recorded',
          talkKpiStatus: 'Distinct Talk KPI interactions recorded',
          planningReviewStatus: 'No schedule source supplied',
          plannedCount: 0,
          plannedMeetings: 0,
          plannedVisits: 0,
          plannedCalls: 0,
          plannedTasks: 0,
          plannedOther: 0,
          plannedDatesCount: 0,
          plannedLateWindowCount: 0,
          latestPlanLabel: null
        }
      ],
      periodEvents: [
        {
          sourceRow: 2,
          doneBy: 'Clarence Lim',
          auditedTimeLabel: '12 Oct 2026 09:00',
          rawAction: 'Added',
          actionGroup: 'Added',
          rawModule: 'Calls',
          activityGroup: 'Call',
          recordName: 'Intro Call',
          relatedModule: 'Accounts',
          relatedName: 'Alpha School',
          accountName: 'Alpha School',
          pipeline: 'Main',
          isCoreActivity: true,
          isRepeatedExact: false,
          talkKpiStatus: 'COUNTED - first eligible Call/Event/Visit row in 15-minute KPI burst'
        }
      ],
      qualifiedPlans: [],
      dataChecks: [],
      generatedAtUtc: '2026-10-18T00:00:00Z'
    });
    vi.mocked(crmClient.downloadCrmActivityLogsExport).mockResolvedValue({
      fileName: 'EduQuest_Activity_Dashboard_Clarence_Lim_2026-10-12_to_2026-10-18.pdf',
      byteLength: 4096
    });

    render(<CrmIntelligenceStudio />);
    fireEvent.click(screen.getByRole('tab', { name: /Activity Intelligence/i }));

    const auditInput = screen.getByLabelText(/Audit Log Export/i);
    const auditFile = new File(['Done By,Action'], 'audit.csv', { type: 'text/csv' });
    fireEvent.change(auditInput, { target: { files: [auditFile] } });
    fireEvent.click(screen.getByRole('button', { name: /Analyze Activity & Talk KPI/i }));

    await waitFor(() => {
      expect(screen.getByText(/INITIAL 30-DAY STAGE/i)).toBeTruthy();
      expect(screen.getByText('Intro Call')).toBeTruthy();
    });

    fireEvent.click(screen.getByRole('button', { name: /Export Clarence Lim A3 PDF/i }));
    await waitFor(() => {
      expect(crmClient.downloadCrmActivityLogsExport).toHaveBeenCalledWith(
        expect.objectContaining({ selectedPerson: 'Clarence Lim' }),
        'pdf'
      );
    });
  });
});
