export type ZohoBiginDataCenter = 'Us' | 'Eu' | 'Au' | 'In' | 'Cn' | 'Jp' | 'Sa' | 'Ca';

export const ZOHO_BIGIN_DATA_CENTERS: ReadonlyArray<{
  readonly code: ZohoBiginDataCenter;
  readonly label: string;
  readonly gateway: string;
}> = [
  { code: 'Us', label: 'United States (.com)', gateway: 'www.zohoapis.com/bigin/v2' },
  { code: 'Eu', label: 'Europe (.eu)', gateway: 'www.zohoapis.eu/bigin/v2' },
  { code: 'Au', label: 'Australia (.com.au)', gateway: 'www.zohoapis.com.au/bigin/v2' },
  { code: 'In', label: 'India (.in)', gateway: 'www.zohoapis.in/bigin/v2' },
  { code: 'Cn', label: 'China (.com.cn)', gateway: 'www.zohoapis.com.cn/bigin/v2' },
  { code: 'Jp', label: 'Japan (.jp)', gateway: 'www.zohoapis.jp/bigin/v2' },
  { code: 'Sa', label: 'Saudi Arabia (.sa)', gateway: 'www.zohoapis.sa/bigin/v2' },
  { code: 'Ca', label: 'Canada (.ca)', gateway: 'www.zohoapis.ca/bigin/v2' }
];

export interface ZohoBiginStatus {
  readonly isEnabled: boolean;
  readonly isConnected: boolean;
  readonly status: string;
  readonly dataCenter: string;
  readonly orgName: string | null;
  readonly orgTimeZone: string;
  readonly licenseEdition: string | null;
  readonly connectedZohoEmail: string | null;
  readonly connectedProfileName: string | null;
  readonly isAdminProfile: boolean;
  readonly supportsIfModifiedSince: boolean;
  readonly grantedScopes: readonly string[];
  readonly connectedAtUtc: string | null;
  readonly lastPreflightAtUtc: string | null;
  readonly lastActivitySyncAtUtc: string | null;
  readonly lastDeletedSyncAtUtc: string | null;
  readonly lastCountReconcileAtUtc: string | null;
  readonly lastErrorCode: string | null;
  readonly lastErrorMessage: string | null;
  readonly cachedTasksCount: number;
  readonly cachedEventsCount: number;
  readonly cachedCallsCount: number;
  readonly cachedNotesCount: number;
  readonly auditEventsCount: number;
  readonly pipelinesCacheCount: number;
  readonly contactsCacheCount: number;
  readonly preflightSummaryJson: string | null;
  readonly lastSyncSummaryJson: string | null;
  readonly oAuthRedirectConfigured: boolean;
  readonly requiredReadScopes: readonly string[];
}

export interface ZohoBiginAuthorizeUrl {
  readonly authorizeUrl: string;
  readonly dataCenter: string;
  readonly state: string;
  readonly scopes: readonly string[];
}

export interface ZohoBiginPreflightCheckItem {
  readonly step: number;
  readonly name: string;
  readonly passed: boolean;
  readonly warning: boolean;
  readonly detail: string;
}

export interface ZohoBiginPreflightReport {
  readonly passed: boolean;
  readonly isAdminProfile: boolean;
  readonly orgId: string | null;
  readonly orgName: string | null;
  readonly orgTimeZone: string;
  readonly licenseEdition: string | null;
  readonly connectedZohoUserId: string | null;
  readonly connectedZohoEmail: string | null;
  readonly connectedProfileName: string | null;
  readonly supportsIfModifiedSince: boolean;
  readonly callsUsesLegacyWhoWhatKeys: boolean;
  readonly teamPipelineCount: number;
  readonly checks: readonly ZohoBiginPreflightCheckItem[];
  readonly verifiedAtUtc: string;
}

export interface ZohoBiginSyncRunResult {
  readonly succeeded: boolean;
  readonly durationMs: number;
  readonly apiCallsUsed: number;
  readonly pipelinesSynced: number;
  readonly contactsSynced: number;
  readonly accountsSynced: number;
  readonly usersSynced: number;
  readonly activeActivitiesUpserted: number;
  readonly deletedRecordsProcessed: number;
  readonly auditEventsAppended: number;
  readonly countDriftSummary: string | null;
  readonly errorMessage: string | null;
  readonly completedAtUtc: string;
}
