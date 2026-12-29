import type { ProblemDetailsError } from '@/types/domain.types';

const DOMAIN_ERROR_GUIDANCE: Record<string, string> = {
  API_UNREACHABLE:
    'If this continues, ask your administrator to check the API service and the web server’s API address.',
  SUBSCRIPTION_DUE_DATE_UNVERIFIED:
    'Verify the subscription next due date against the vendor portal before recording a payment.',
  SHARED_ACCOUNT_PROTECTION_BLOCKED:
    'This shared service account still has active employee assignments. Provide an explicit audit override reason or remove dependent seats first.',
  OPTIMISTIC_CONCURRENCY_CONFLICT:
    'This record was updated by another administrator while you were viewing it. Reload the latest version and re-apply your change.',
  PARENT_SECTION_STILL_HIDDEN:
    'Restore the parent heading section first before restoring a nested child section.',
  GOOGLE_IDENTITY_NOT_BOUND:
    'Your Google Workspace account has not been linked to EduQuest yet. Confirm first-time account binding to continue.',
  GOOGLE_OIDC_INVALID:
    'Google Sign-In verification failed or expired. Retry signing in with your organization Google Workspace account.',
  GOOGLE_SUBJECT_IMMUTABLE_CONFLICT:
    'This account is already bound to a different Google Workspace identity. Contact a Security Administrator for an audited rebind.',
  THIRD_PARTY_LEGACY_V1_BLOCKED:
    'The legacy horizontal third-party spreadsheet format is blocked. Migrate the sheet to ThirdPartyCompactV2.',
  SCHEMA_CONTRACT_TAB_MISMATCH:
    'Enter the tab this contract reads and copy the headers from that tab, then run the check again.',
  SCHEMA_CONTRACT_RECHECK_REQUIRED:
    'Run the contract check again on the named tab. The new result replaces the old one.',
  SCHEMA_HEADER_DRIFT_DETECTED:
    'Correct the sheet headers to match the contract, then run the contract check again.',
  UNRESOLVED_BLOCKING_QUALITY_EXCEPTIONS:
    'Resolve or triage all blocking data-quality exceptions before running a staging migration rehearsal.'
};

export interface TranslatedUiError {
  readonly status: number;
  readonly errorCode: string;
  readonly summary: string;
  readonly actionableGuidance: string;
  readonly correlationId: string;
  readonly fieldErrors: Record<string, ReadonlyArray<string>>;
  readonly isConcurrencyConflict: boolean;
}

export function translateProblemDetails(raw: unknown, fallbackStatus = 500): TranslatedUiError {
  const obj = (typeof raw === 'object' && raw !== null ? raw : {}) as Partial<ProblemDetailsError> & {
    errors?: Record<string, string[]>;
  };

  const status = typeof obj.status === 'number' ? obj.status : fallbackStatus;
  const errorCode = typeof obj.errorCode === 'string' && obj.errorCode.length > 0 ? obj.errorCode : `HTTP_${status}`;
  const summary =
    typeof obj.detail === 'string' && obj.detail.length > 0
      ? obj.detail
      : typeof obj.title === 'string' && obj.title.length > 0
        ? obj.title
        : 'An unexpected error occurred while processing your request.';

  const actionableGuidance =
    DOMAIN_ERROR_GUIDANCE[errorCode] ??
    (status === 409 || status === 412
      ? DOMAIN_ERROR_GUIDANCE.OPTIMISTIC_CONCURRENCY_CONFLICT
      : 'Review the highlighted fields or share the correlation ID with platform support.');

  return {
    status,
    errorCode,
    summary,
    actionableGuidance,
    correlationId: typeof obj.correlationId === 'string' ? obj.correlationId : 'local',
    fieldErrors: obj.fieldErrors ?? obj.errors ?? {},
    isConcurrencyConflict: status === 409 && errorCode === 'OPTIMISTIC_CONCURRENCY_CONFLICT'
  };
}
