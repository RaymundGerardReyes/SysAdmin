import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type ApplicationUserSummaryDto = ApiSchema<'ApplicationUserSummaryDto'>;
export type ApplicationUserDetailDto = ApiSchema<'ApplicationUserDetailDto'>;
export type ApplicationUserCreatedDto = ApiSchema<'ApplicationUserCreatedDto'>;
export type ApplicationUserUpdatedDto = ApiSchema<'ApplicationUserUpdatedDto'>;
export type CreateUserRequest = ApiSchema<'CreateUserRequest'>;
export type UpdateUserRequest = ApiSchema<'UpdateUserRequest'>;
export type CursorPageOfApplicationUserSummaryDto = ApiSchema<'CursorPageOfApplicationUserSummaryDto'>;
export type ApplicationUserReactivatedDto = ApiSchema<'ApplicationUserReactivatedDto'>;
export type ApplicationUserSuspendedDto = ApiSchema<'ApplicationUserSuspendedDto'>;
export type UserSessionSummaryDto = ApiSchema<'UserSessionSummaryDto'>;
export type SessionRevocationResultDto = ApiSchema<'SessionRevocationResultDto'>;
export type EmergencyDisableResultDto = ApiSchema<'EmergencyDisableResultDto'>;
export type LoginRegistrySyncHealthDto = ApiSchema<'LoginRegistrySyncHealthDto'>;
export type LoginRegistrySyncResultDto = ApiSchema<'LoginRegistrySyncResultDto'>;

/** Backward-compatible alias for OpenAPI ApplicationUserSummaryDto */
export type ApplicationUserSummary = ApplicationUserSummaryDto;

export interface ListApplicationUsersParams {
  readonly status?: string;
  readonly search?: string;
  readonly cursor?: string;
  readonly pageSize?: number;
}

export function listApplicationUsers(params: ListApplicationUsersParams = {}) {
  const qs = new URLSearchParams();
  if (params.status) qs.set('status', params.status);
  if (params.search) qs.set('search', params.search);
  if (params.cursor) qs.set('cursor', params.cursor);
  if (params.pageSize) qs.set('pageSize', String(params.pageSize));
  const suffix = qs.toString() ? `?${qs.toString()}` : '';
  return browserApiFetch<CursorPageOfApplicationUserSummaryDto>(`/api/v1/identity/users${suffix}`);
}

export function getApplicationUserById(userId: string) {
  return browserApiFetch<ApplicationUserDetailDto>(
    `/api/v1/identity/users/${encodeURIComponent(userId)}`
  );
}

export function createApplicationUser(payload: CreateUserRequest) {
  return browserApiFetch<ApplicationUserCreatedDto>('/api/v1/identity/users', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'usr-create'
  });
}

export function updateApplicationUser(userId: string, payload: UpdateUserRequest) {
  return browserApiFetch<ApplicationUserUpdatedDto>(
    `/api/v1/identity/users/${encodeURIComponent(userId)}`,
    {
      method: 'PUT',
      body: payload,
      idempotencyPrefix: 'usr-update'
    }
  );
}

export function listUserSessions(userId: string, activeOnly = true) {
  return browserApiFetch<ReadonlyArray<UserSessionSummaryDto>>(
    `/api/v1/identity/users/${encodeURIComponent(userId)}/sessions?activeOnly=${String(activeOnly)}`
  );
}

export function reactivateApplicationUser(
  userId: string,
  expectedRowVersion: number,
  auditReason: string
) {
  return browserApiFetch<ApplicationUserReactivatedDto>(
    `/api/v1/identity/users/${encodeURIComponent(userId)}/reactivate`,
    {
      method: 'POST',
      body: { expectedRowVersion, auditReason },
      idempotencyPrefix: 'usr-reactivate'
    }
  );
}

export function suspendApplicationUser(
  userId: string,
  expectedRowVersion: number,
  auditReason: string
) {
  return browserApiFetch<ApplicationUserSuspendedDto>(
    `/api/v1/identity/users/${encodeURIComponent(userId)}/suspend`,
    {
      method: 'POST',
      body: { expectedRowVersion, auditReason },
      idempotencyPrefix: 'usr-suspend'
    }
  );
}

export function revokeUserSessions(targetUserId: string, auditReason: string) {
  return browserApiFetch<SessionRevocationResultDto>(
    `/api/v1/identity/users/${encodeURIComponent(targetUserId)}/sessions/revoke`,
    {
      method: 'POST',
      body: { auditReason },
      idempotencyPrefix: 'usr-revoke'
    }
  );
}

export function emergencyDisableUser(targetUserId: string, auditReason: string) {
  return browserApiFetch<EmergencyDisableResultDto>(
    `/api/v1/identity/users/${encodeURIComponent(targetUserId)}/emergency-disable`,
    {
      method: 'POST',
      body: { auditReason },
      idempotencyPrefix: 'usr-disable'
    }
  );
}

export function rebindGoogleIdentity(
  targetUserId: string,
  payload: ApiSchema<'RebindGoogleRequest'>
) {
  return browserApiFetch<ApiSchema<'RebindGoogleIdentityResultDto'>>(
    `/api/v1/identity/users/${encodeURIComponent(targetUserId)}/rebind-google`,
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'usr-rebind'
    }
  );
}

export function getLoginRegistrySyncHealth() {
  return browserApiFetch<LoginRegistrySyncHealthDto>('/api/v1/migration/login-registry-sync/health');
}

export function triggerLoginRegistrySync(mode: 'DryRun' | 'Apply') {
  return browserApiFetch<LoginRegistrySyncResultDto>('/api/v1/migration/login-registry-sync/run', {
    method: 'POST',
    body: { mode, spreadsheetId: null, inlineEntries: [] },
    idempotencyPrefix: `sync-${mode.toLowerCase()}`
  });
}
