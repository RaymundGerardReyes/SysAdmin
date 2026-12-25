export type CrmBinaryFormat = 'xlsx' | 'pdf';

export interface UpcomingItinerariesSourceSummary {
  readonly totalSourceRows: number;
  readonly includedRows: number;
  readonly outsideWindowRows: number;
  readonly closedRows: number;
  readonly unknownStatusRows: number;
  readonly invalidDateRows: number;
  readonly blankOwnerRows: number;
  readonly excludedOwnerRows: number;
  readonly duplicateIdRows: number;
}

export interface UpcomingItineraryItem {
  readonly dueDate: string;
  readonly dueDateLabel: string;
  readonly itineraryType: string;
  readonly subject: string;
  readonly relatedTo: string;
  readonly contactName: string;
  readonly priority: string;
  readonly status: string;
  readonly notes: string;
}

export interface UpcomingItineraryOwnerSection {
  readonly taskOwner: string;
  readonly planCount: number;
  readonly distinctDateCount: number;
  readonly firstDate: string;
  readonly lastDate: string;
  readonly dateSpanLabel: string;
  readonly items: readonly UpcomingItineraryItem[];
}

export interface UpcomingItinerarySourceCheck {
  readonly severity: string;
  readonly sourceRow: number;
  readonly taskOwner: string;
  readonly checkName: string;
  readonly sourceValueOrNote: string;
  readonly recommendedAction: string;
}

export interface UpcomingItinerariesReport {
  readonly sourceLabel: string;
  readonly startDate: string;
  readonly endDate: string;
  readonly windowLabel: string;
  readonly upcomingPlansCount: number;
  readonly taskOwnerCount: number;
  readonly plannedDateCount: number;
  readonly reviewItemCount: number;
  readonly sourceSummary: UpcomingItinerariesSourceSummary;
  readonly ownerSections: readonly UpcomingItineraryOwnerSection[];
  readonly sourceChecks: readonly UpcomingItinerarySourceCheck[];
  readonly generatedAtUtc: string;
}

export interface CrmActorSummary {
  readonly personName: string;
  readonly allSourceEvents: number;
  readonly periodEvents: number;
  readonly activityChanges: number;
  readonly distinctTalkKpi: number;
  readonly meetingEvents: number;
  readonly callEvents: number;
  readonly taskEvents: number;
  readonly noteEvents: number;
  readonly emailEvents: number;
  readonly pipelineEvents: number;
  readonly otherEvents: number;
  readonly addedCount: number;
  readonly updatedCount: number;
  readonly deletedCount: number;
  readonly repeatExtras: number;
  readonly adminExportEvents: number;
  readonly activeDatesCount: number;
  readonly distinctRecordsCount: number;
  readonly distinctAccountsCount: number;
  readonly latestEditLabel: string | null;
  readonly activityReviewStatus: string;
  readonly talkKpiStatus: string;
  readonly planningReviewStatus: string;
  readonly plannedCount: number;
  readonly plannedMeetings: number;
  readonly plannedVisits: number;
  readonly plannedCalls: number;
  readonly plannedTasks: number;
  readonly plannedOther: number;
  readonly plannedDatesCount: number;
  readonly plannedLateWindowCount: number;
  readonly latestPlanLabel: string | null;
}

export interface CrmTaggedAuditEvent {
  readonly sourceRow: number;
  readonly doneBy: string;
  readonly auditedTimeLabel: string;
  readonly rawAction: string;
  readonly actionGroup: string;
  readonly rawModule: string;
  readonly activityGroup: string;
  readonly recordName: string;
  readonly relatedModule: string;
  readonly relatedName: string;
  readonly accountName: string;
  readonly pipeline: string;
  readonly isCoreActivity: boolean;
  readonly isRepeatedExact: boolean;
  readonly talkKpiStatus: string;
}

export interface CrmPlannedItem {
  readonly sourceRow: number;
  readonly owner: string;
  readonly planKind: string;
  readonly dueDateLabel: string;
  readonly subject: string;
  readonly status: string;
  readonly assessment: string;
}

export interface CrmDataCheckIssue {
  readonly severity: string;
  readonly source: string;
  readonly sourceRow: string;
  readonly fieldName: string;
  readonly observedValue: string;
  readonly issue: string;
  readonly handling: string;
}

export interface CrmActivityReport {
  readonly auditSourceLabel: string;
  readonly scheduleSourceLabel: string | null;
  readonly planProvided: boolean;
  readonly planCompleteConfirmed: boolean;
  readonly activityStart: string;
  readonly activityEnd: string;
  readonly activityDays: number;
  readonly planningStart: string;
  readonly planningEnd: string;
  readonly gapStart: string;
  readonly lowThreshold: number;
  readonly targetStageLabel: string;
  readonly originalAuditRows: number;
  readonly excludedAuditRows: number;
  readonly analyzedAuditRows: number;
  readonly unattributedAuditRows: number;
  readonly excludedPlanRows: number;
  readonly peopleAnalyzedCount: number;
  readonly periodLoggedActionsCount: number;
  readonly periodActivityChangesCount: number;
  readonly totalDistinctTalkKpiCount: number;
  readonly peopleToReviewCount: number;
  readonly actors: readonly CrmActorSummary[];
  readonly periodEvents: readonly CrmTaggedAuditEvent[];
  readonly qualifiedPlans: readonly CrmPlannedItem[];
  readonly dataChecks: readonly CrmDataCheckIssue[];
  readonly generatedAtUtc: string;
}
