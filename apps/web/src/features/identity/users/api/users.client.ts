import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type SessionRevocationResultDto = ApiSchema<'SessionRevocationResultDto'>;
export type EmergencyDisableResultDto = ApiSchema<'EmergencyDisableResultDto'>;
export type LoginRegistrySyncHealthDto = ApiSchema<'LoginRegistrySyncHealthDto'>;
export type LoginRegistrySyncResultDto = ApiSchema<'LoginRegistrySyncResultDto'>;

export interface ApplicationUserSummary {
  readonly id: string;
  readonly businessId: string;
  readonly email: string;
  readonly displayName: string;
  readonly userStatus: string;
  readonly registryDesiredStatus: string;
  readonly hasGoogleBound: boolean;
  readonly activeSessionCount: number;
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
