import type { Page, Route } from '@playwright/test';

export const AUTH_COOKIE = { name: 'eq_session_id', value: 'e2e-session-01', domain: '127.0.0.1', path: '/' };

export const PREFLIGHT_REPORT = {
  passed: true, isAdminProfile: true, orgId: 'ORG-1', orgName: 'EduQuest Bigin Org',
  orgTimeZone: 'Asia/Manila', licenseEdition: 'Express', connectedZohoUserId: 'U-1',
  connectedZohoEmail: 'admin@bigin.edu', connectedProfileName: 'Administrator',
  supportsIfModifiedSince: true, callsUsesLegacyWhoWhatKeys: false, teamPipelineCount: 2,
  checks: [
    { step: 1, name: 'Organization & Regional DC (/org)', passed: true, warning: false, detail: 'Connected to EduQuest Bigin Org (Us, TZ: Asia/Manila).' },
    { step: 2, name: 'Administrator Role Hierarchy (/users?type=CurrentUser)', passed: true, warning: false, detail: 'Verified Administrator profile.' },
    { step: 3, name: 'Live Module Field Discovery (/settings/fields)', passed: true, warning: false, detail: 'v2 Contact_Name/Related_To detected.' },
    { step: 4, name: 'Team Pipelines & Layouts (/settings/layouts?module=Pipelines)', passed: true, warning: false, detail: 'Discovered 2 Team Pipeline layout(s).' },
    { step: 5, name: 'Deleted Ledger & If-Modified-Since Probe', passed: true, warning: false, detail: 'GET /Tasks/deleted?type=all OK; If-Modified-Since supported.' }
  ],
  verifiedAtUtc: '2026-12-31T01:00:00Z'
};

export function makeStatus(overrides: Record<string, unknown> = {}) {
  return {
    isEnabled: true, isConnected: true, status: 'Connected', dataCenter: 'Us',
    orgName: 'EduQuest Bigin Org', orgTimeZone: 'Asia/Manila', licenseEdition: 'Express',
    connectedZohoEmail: 'admin@bigin.edu', connectedProfileName: 'Administrator',
    isAdminProfile: true, supportsIfModifiedSince: true,
    grantedScopes: ['ZohoBigin.modules.tasks.READ', 'ZohoBigin.modules.events.READ', 'ZohoBigin.modules.calls.READ'],
    connectedAtUtc: '2026-12-31T00:00:00Z', lastPreflightAtUtc: '2026-12-31T01:00:00Z',
    lastActivitySyncAtUtc: '2026-12-31T02:00:00Z', lastDeletedSyncAtUtc: '2026-12-31T02:00:00Z',
    lastCountReconcileAtUtc: '2026-12-31T02:00:00Z', lastErrorCode: null, lastErrorMessage: null,
    cachedTasksCount: 12, cachedEventsCount: 4, cachedCallsCount: 18, cachedNotesCount: 3,
    auditEventsCount: 64, pipelinesCacheCount: 9, contactsCacheCount: 25,
    preflightSummaryJson: JSON.stringify(PREFLIGHT_REPORT), lastSyncSummaryJson: null,
    oAuthRedirectConfigured: true,
    requiredReadScopes: ['ZohoBigin.modules.tasks.READ', 'ZohoBigin.modules.events.READ', 'ZohoBigin.modules.calls.READ'],
    ...overrides
  };
}

export const SAMPLE_ITINERARY_REPORT = {
  sourceLabel: 'Zoho Bigin Live API (EduQuest Bigin Org)',
  startDate: '2026-12-31',
  endDate: '2027-01-06',
  windowLabel: '31 Dec 2026 - 06 Jan 2027',
  upcomingPlansCount: 2,
  taskOwnerCount: 1,
  plannedDateCount: 2,
  reviewItemCount: 0,
  sourceSummary: { totalSourceRows: 2, includedRows: 2, outsideWindowRows: 0, closedRows: 0, unknownStatusRows: 0, invalidDateRows: 0, blankOwnerRows: 0, excludedOwnerRows: 0, duplicateIdRows: 0 },
  ownerSections: [
    {
      taskOwner: 'Ana Reyes',
      planCount: 2,
      distinctDateCount: 2,
      firstDate: '2027-01-02',
      lastDate: '2027-01-04',
      dateSpanLabel: '02 Jan - 04 Jan',
      items: [
        { dueDate: '2027-01-02', dueDateLabel: 'Sat, 02 Jan', itineraryType: 'Visit', subject: 'School Visit Metro High', relatedTo: 'Metro School Renewal', contactName: 'Principal Cruz', priority: 'High', status: 'Not Started', notes: 'Demo deck' },
        { dueDate: '2027-01-04', dueDateLabel: 'Mon, 04 Jan', itineraryType: 'Call', subject: 'Follow-up Call Xavier', relatedTo: 'Xavier Deal', contactName: 'Dr. Lim', priority: 'Normal', status: 'In Progress', notes: '' }
      ]
    }
  ],
  sourceChecks: [],
  generatedAtUtc: '2026-12-31T02:05:00Z',
  discoveredActors: [
    { crmName: 'Ana Reyes', isIncluded: true, purposeTag: 'Weekly Itinerary Briefing', matchedEmployeeId: 'emp-1', employeeBusinessId: 'EMP-00001', matchedWorkEmail: 'ana@eduquest.internal', departmentName: 'Sales', hasGoogleChatIdentity: true, metricCount: 2 }
  ]
};

export const SAMPLE_ACTIVITY_REPORT = {
  auditSourceLabel: 'Zoho Bigin GET-Only Audit Ledger (EduQuest Bigin Org)',
  scheduleSourceLabel: 'Zoho Bigin Live Schedule',
  planProvided: true,
  planCompleteConfirmed: true,
  activityStart: '2026-12-25',
  activityEnd: '2026-12-31',
  activityDays: 7,
  planningStart: '2027-01-01',
  planningEnd: '2027-01-07',
  gapStart: '2027-01-04',
  lowThreshold: 2,
  targetStageLabel: 'FULL-TARGET STAGE',
  originalAuditRows: 5,
  excludedAuditRows: 0,
  analyzedAuditRows: 5,
  unattributedAuditRows: 0,
  excludedPlanRows: 0,
  peopleAnalyzedCount: 1,
  periodLoggedActionsCount: 5,
  periodActivityChangesCount: 5,
  totalDistinctTalkKpiCount: 3,
  peopleToReviewCount: 0,
  actors: [
    {
      personName: 'Ana Reyes', allSourceEvents: 5, periodEvents: 5, activityChanges: 5, distinctTalkKpi: 3,
      meetingEvents: 1, callEvents: 2, taskEvents: 2, noteEvents: 0, emailEvents: 0, pipelineEvents: 0, otherEvents: 0,
      addedCount: 4, updatedCount: 1, deletedCount: 0, repeatExtras: 0, adminExportEvents: 0,
      activeDatesCount: 3, distinctRecordsCount: 4, distinctAccountsCount: 2, latestEditLabel: '30 Dec 2026 11:00',
      activityReviewStatus: 'Activity edits recorded', talkKpiStatus: 'Distinct Talk KPI interactions recorded',
      planningReviewStatus: 'Planned entries recorded', plannedCount: 2, plannedMeetings: 1, plannedVisits: 1,
      plannedCalls: 0, plannedTasks: 0, plannedOther: 0, plannedDatesCount: 2, plannedLateWindowCount: 1, latestPlanLabel: '05 Jan 2027 09:00'
    }
  ],
  periodEvents: [
    { sourceRow: 1, doneBy: 'Ana Reyes', auditedTimeLabel: '30 Dec 2026 10:35', action: 'Added', actionGroup: 'Added', module: 'Calls', activityGroup: 'Call', recordName: 'Discovery Call', relatedModule: 'Pipelines', relatedName: 'Metro School Renewal', accountName: 'Metro High', pipeline: 'Schools / Renewal', isCoreActivity: true, isRepeatExtra: false, talkKpiStatus: 'COUNTED - first eligible Call/Event/Visit row in 15-minute KPI burst' }
  ],
  qualifiedPlans: [
    { sourceRow: 1, owner: 'Ana Reyes', activityKind: 'Visit', subject: 'School Visit Metro High', status: 'Not Started', scheduledAtLabel: '02 Jan 2027 09:00', relatedTo: 'Metro High', assessment: 'Scheduled in window' }
  ],
  dataChecks: [],
  generatedAtUtc: '2026-12-31T02:05:00Z',
  discoveredActors: [
    { crmName: 'Ana Reyes', isIncluded: true, purposeTag: 'Talk KPI Review', matchedEmployeeId: 'emp-1', employeeBusinessId: 'EMP-00001', matchedWorkEmail: 'ana@eduquest.internal', departmentName: 'Sales', hasGoogleChatIdentity: true, metricCount: 5 }
  ]
};

export const SAMPLE_SCHEDULE = {
  id: '00000000-0000-0000-0000-000000000101',
  scheduleBusinessId: 'CRMSCH-00001',
  title: 'Weekly Live Bigin Itineraries',
  purposeSummary: 'Field Ops',
  reportKind: 'UpcomingItineraries',
  sourceKind: 'ZohoBiginLiveApi',
  stagedFileName: null,
  googleSheetId: null,
  googleSheetTabName: null,
  formats: ['xlsx'],
  visibilityMode: 'RestrictedPortalVaultLink',
  targetSpaceName: 'spaces/AAA',
  authorizedViewerEmails: ['mgr@eduquest.internal'],
  selfScopePerRecipientDm: false,
  cadence: 'Weekly',
  daysOfWeekMask: 2,
  localSendTime: '08:00',
  ianaTimeZone: 'Asia/Manila',
  effectiveFromDate: '2026-12-31',
  effectiveUntilDate: null,
  rollingWindowDays: 7,
  retentionDays: 30,
  nextRunAtUtc: '2027-01-04T00:00:00Z',
  upcomingRunsUtc: ['2027-01-04T00:00:00Z'],
  lastRunAtUtc: null,
  lastRunStatus: 'Queued',
  status: 'Active',
  ownerChatConnected: true,
  ownerChatStatus: 'Connected',
  createdAtUtc: '2026-12-31T01:00:00Z'
};

export const SAMPLE_DELIVERY = {
  id: '00000000-0000-0000-0000-000000000201',
  deliveryBusinessId: 'CRMDLV-00001',
  scheduleId: SAMPLE_SCHEDULE.id,
  senderDisplayName: 'E2E Admin',
  senderEmail: 'admin@eduquest.internal',
  reportKind: 'UpcomingItineraries',
  title: 'Weekly Live Bigin Itineraries',
  purposeSummary: 'Field Ops',
  windowLabel: '31 Dec 2026 - 06 Jan 2027',
  includedActors: ['Ana Reyes'],
  visibilityMode: 'RestrictedPortalVaultLink',
  targetSpaceName: 'spaces/AAA',
  googleChatMessageName: 'spaces/AAA/messages/1',
  deliveryStatus: 'Delivered',
  failureDetail: null,
  primaryFileName: 'EduQuest_Upcoming_Itineraries.xlsx',
  availableFormats: ['xlsx'],
  expiresAtUtc: '2027-01-30T01:00:00Z',
  createdAtUtc: '2026-12-31T02:00:00Z',
  viewerGrants: [
    { grantId: 'g-1', normalizedEmail: 'mgr@eduquest.internal', dmSpaceName: null, deliveryStatus: 'Delivered', firstViewedAtUtc: '2026-12-31T02:10:00Z', lastDownloadedAtUtc: null, downloadCount: 1 }
  ]
};

export async function setupBiginE2e(page: Page, initialStatus = makeStatus()) {
  await page.context().addCookies([AUTH_COOKIE]);
  let currentStatus = { ...initialStatus };
  const captured: Array<{ url: string; method: string; body: unknown; headers: Record<string, string> }> = [];

  await page.route('**/api/v1/notifications**', (r) => r.fulfill({ status: 200, contentType: 'application/json', body: '[]' }));
  await page.route('**/api/v1/integrations/google-chat/status', (r) => r.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ isEnabled: true, isConnected: true, status: 'Connected' }) }));
  await page.route('**/api/v1/integrations/google-chat/spaces*', (r) => r.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ spaces: [{ spaceName: 'spaces/AAA', spaceId: 'AAA', displayName: 'Sales Ops Space', spaceType: 'SPACE' }] }) }));
  await page.route('**/api/v1/core/employees*', (r) => r.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ items: [{ workEmail: 'mgr@eduquest.internal', derivedFullName: 'Sales Manager', businessId: 'EMP-00002', departmentName: 'Sales' }] }) }));

  const record = async (route: Route) => {
    let body: unknown = null;
    try { body = route.request().postDataJSON(); } catch { body = route.request().postData(); }
    captured.push({ url: route.request().url(), method: route.request().method(), body, headers: route.request().headers() });
  };

  await page.route('**/api/v1/integrations/zoho-bigin/status', async (route) => {
    await record(route);
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(currentStatus) });
  });
  await page.route('**/api/v1/integrations/zoho-bigin/oauth-authorize-url*', async (route) => {
    await record(route);
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ authorizeUrl: '#zoho-oauth-redirect', dataCenter: 'Us', state: 'Us:e2estate', scopes: currentStatus.requiredReadScopes }) });
  });
  await page.route('**/api/v1/integrations/zoho-bigin/connect', async (route) => {
    await record(route);
    currentStatus = makeStatus();
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(currentStatus) });
  });
  await page.route('**/api/v1/integrations/zoho-bigin/connection', async (route) => {
    await record(route);
    currentStatus = makeStatus({ isConnected: false, status: 'Disconnected', cachedTasksCount: 0, auditEventsCount: 0 });
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ disconnected: true }) });
  });
  await page.route('**/api/v1/integrations/zoho-bigin/preflight', async (route) => {
    await record(route);
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(PREFLIGHT_REPORT) });
  });
  await page.route('**/api/v1/integrations/zoho-bigin/sync', async (route) => {
    await record(route);
    currentStatus = { ...currentStatus, cachedTasksCount: 15, auditEventsCount: 72 };
    await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ succeeded: true, durationMs: 95, apiCallsUsed: 6, pipelinesSynced: 2, contactsSynced: 3, accountsSynced: 2, usersSynced: 2, activeActivitiesUpserted: 15, deletedRecordsProcessed: 1, auditEventsAppended: 8, countDriftSummary: 'Tasks: 15/15', errorMessage: null, completedAtUtc: '2026-12-31T02:30:00Z' }) });
  });

  await page.route('**/api/v1/reporting/crm/upcoming-itineraries/analyze', async (route) => { await record(route); await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(SAMPLE_ITINERARY_REPORT) }); });
  await page.route('**/api/v1/reporting/crm/upcoming-itineraries/export', async (route) => { await record(route); const b = route.request().postDataJSON() as { format?: string }; await route.fulfill({ status: 200, headers: { 'content-type': 'application/octet-stream', 'content-disposition': `attachment; filename="EduQuest_Itineraries.${b.format || 'xlsx'}"` }, body: 'binary-file' }); });
  await page.route('**/api/v1/reporting/crm/activity-logs/analyze', async (route) => { await record(route); await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify(SAMPLE_ACTIVITY_REPORT) }); });
  await page.route('**/api/v1/reporting/crm/activity-logs/export', async (route) => { await record(route); const b = route.request().postDataJSON() as { format?: string }; await route.fulfill({ status: 200, headers: { 'content-type': 'application/octet-stream', 'content-disposition': `attachment; filename="EduQuest_Activity.${b.format || 'xlsx'}"` }, body: 'binary-file' }); });
  await page.route('**/api/v1/reporting/crm/forward', async (route) => { await record(route); await route.fulfill({ status: 201, contentType: 'application/json', body: JSON.stringify(SAMPLE_DELIVERY) }); });
  await page.route('**/api/v1/reporting/crm/schedules', async (route) => {
    await record(route);
    if (route.request().method() === 'POST') await route.fulfill({ status: 201, contentType: 'application/json', body: JSON.stringify(SAMPLE_SCHEDULE) });
    else await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify([SAMPLE_SCHEDULE]) });
  });
  await page.route('**/api/v1/reporting/crm/schedules/*/run-now', async (route) => { await record(route); await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ ...SAMPLE_SCHEDULE, lastRunStatus: 'Queued (Manual)' }) }); });
  await page.route('**/api/v1/reporting/crm/schedules/*/status', async (route) => { await record(route); const b = route.request().postDataJSON() as { pause?: boolean }; await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify({ ...SAMPLE_SCHEDULE, status: b.pause ? 'Paused' : 'Active' }) }); });
  await page.route('**/api/v1/reporting/crm/deliveries', async (route) => { await record(route); await route.fulfill({ status: 200, contentType: 'application/json', body: JSON.stringify([SAMPLE_DELIVERY]) }); });

  return { captured, setStatus: (s: Record<string, unknown>) => { currentStatus = makeStatus(s); } };
}
