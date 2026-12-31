import type {
  CrmBinaryFormat,
  CrmDeliveryVisibilityMode,
  CrmReportKind,
  CrmScheduleCadence,
  CrmScheduleSourceKind
} from './crm-intelligence.types';

export interface CrmDistributionFilterSnapshot {
  readonly startDate?: string | null;
  readonly endDate?: string | null;
  readonly activityStart?: string | null;
  readonly activityDays?: number | null;
  readonly planningStart?: string | null;
  readonly planningEnd?: string | null;
  readonly lowThreshold: number;
  readonly planCompleteConfirmed: boolean;
  readonly includedActors: readonly string[];
  readonly excludedActors: readonly string[];
  readonly actorPurposes: Record<string, string>;
}

export interface CrmViewerGrant {
  readonly grantId: string;
  readonly normalizedEmail: string;
  readonly dmSpaceName: string | null;
  readonly deliveryStatus: string;
  readonly firstViewedAtUtc: string | null;
  readonly lastDownloadedAtUtc: string | null;
  readonly downloadCount: number;
}

export interface CrmReportDelivery {
  readonly id: string;
  readonly deliveryBusinessId: string;
  readonly scheduleId: string | null;
  readonly senderDisplayName: string;
  readonly senderEmail: string;
  readonly reportKind: string;
  readonly title: string;
  readonly purposeSummary: string;
  readonly windowLabel: string;
  readonly includedActors: readonly string[];
  readonly visibilityMode: string;
  readonly targetSpaceName: string | null;
  readonly googleChatMessageName: string | null;
  readonly deliveryStatus: string;
  readonly failureDetail: string | null;
  readonly primaryFileName: string;
  readonly availableFormats: readonly string[];
  readonly expiresAtUtc: string;
  readonly createdAtUtc: string;
  readonly viewerGrants: readonly CrmViewerGrant[];
}

export interface CrmAutoSendSchedule {
  readonly id: string;
  readonly scheduleBusinessId: string;
  readonly title: string;
  readonly purposeSummary: string;
  readonly reportKind: string;
  readonly sourceKind: string;
  readonly stagedFileName: string | null;
  readonly googleSheetId: string | null;
  readonly googleSheetTabName: string | null;
  readonly formats: readonly string[];
  readonly visibilityMode: string;
  readonly targetSpaceName: string | null;
  readonly authorizedViewerEmails: readonly string[];
  readonly selfScopePerRecipientDm: boolean;
  readonly cadence: string;
  readonly daysOfWeekMask: number;
  readonly localSendTime: string;
  readonly ianaTimeZone: string;
  readonly effectiveFromDate: string;
  readonly effectiveUntilDate: string | null;
  readonly rollingWindowDays: number;
  readonly retentionDays: number;
  readonly nextRunAtUtc: string | null;
  readonly upcomingRunsUtc: readonly string[];
  readonly lastRunAtUtc: string | null;
  readonly lastRunStatus: string | null;
  readonly status: string;
  readonly ownerChatConnected: boolean;
  readonly ownerChatStatus: string;
  readonly createdAtUtc: string;
}

export interface CrmSharedReportDetail {
  readonly deliveryId: string;
  readonly deliveryBusinessId: string;
  readonly title: string;
  readonly purposeSummary: string;
  readonly windowLabel: string;
  readonly senderDisplayName: string;
  readonly senderEmail: string;
  readonly reportKind: string;
  readonly includedActors: readonly string[];
  readonly reportSummaryJson: string;
  readonly primaryFileName: string;
  readonly availableFormats: readonly string[];
  readonly expiresAtUtc: string;
  readonly createdAtUtc: string;
  readonly isExpired: boolean;
  readonly viewerGrants: readonly CrmViewerGrant[];
}

export interface CrmSpaceViewerAlignment {
  readonly spaceId: string;
  readonly totalHumanMembers: number;
  readonly matchedMembers: readonly string[];
  readonly unlistedMembers: readonly string[];
}

export interface ForwardCrmReportPayload {
  readonly reportKind: CrmReportKind;
  readonly title: string;
  readonly purposeSummary: string;
  readonly primaryFileName?: string | null;
  readonly primaryFileBase64?: string | null;
  readonly scheduleFileName?: string | null;
  readonly scheduleFileBase64?: string | null;
  readonly filter: CrmDistributionFilterSnapshot;
  readonly formats: readonly CrmBinaryFormat[];
  readonly visibilityMode: CrmDeliveryVisibilityMode;
  readonly targetSpaceName?: string | null;
  readonly authorizedViewerEmails: readonly string[];
  readonly selfScopePerRecipientDm: boolean;
  readonly coverMessage?: string | null;
  readonly retentionDays: number;
  readonly useZohoBiginLive?: boolean;
}

export interface CreateCrmSchedulePayload {
  readonly title: string;
  readonly purposeSummary: string;
  readonly reportKind: CrmReportKind;
  readonly sourceKind: CrmScheduleSourceKind;
  readonly stagedFileName?: string | null;
  readonly stagedFileBase64?: string | null;
  readonly stagedScheduleFileName?: string | null;
  readonly stagedScheduleFileBase64?: string | null;
  readonly googleSheetId?: string | null;
  readonly googleSheetTabName?: string | null;
  readonly filter: CrmDistributionFilterSnapshot;
  readonly formats: readonly CrmBinaryFormat[];
  readonly visibilityMode: CrmDeliveryVisibilityMode;
  readonly targetSpaceName?: string | null;
  readonly authorizedViewerEmails: readonly string[];
  readonly selfScopePerRecipientDm: boolean;
  readonly coverMessageTemplate?: string | null;
  readonly cadence: CrmScheduleCadence;
  readonly daysOfWeekMask: number;
  readonly localSendTime: string;
  readonly ianaTimeZone: string;
  readonly effectiveFromDate: string;
  readonly effectiveUntilDate?: string | null;
  readonly rollingWindowDays: number;
  readonly retentionDays: number;
}
