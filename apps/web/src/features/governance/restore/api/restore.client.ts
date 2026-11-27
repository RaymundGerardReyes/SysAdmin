import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type RecordVersionDiffDto = ApiSchema<'RecordVersionDiffDto'>;
export type SafeRestoreRequest = ApiSchema<'SafeRestoreRequest'>;
export type SafeRestoreResultDto = ApiSchema<'SafeRestoreResultDto'>;

export function compareRecordVersionDiff(versionId: string) {
  return browserApiFetch<RecordVersionDiffDto>(
    `/api/v1/governance/safe-restore/versions/${encodeURIComponent(versionId)}/diff`
  );
}

export function executeSafeFieldRestore(payload: SafeRestoreRequest) {
  return browserApiFetch<SafeRestoreResultDto>('/api/v1/governance/safe-restore/restore', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'safe-restore'
  });
}
