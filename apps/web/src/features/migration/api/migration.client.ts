import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type ContractRegistryStatusDto = ApiSchema<'ContractRegistryStatusDto'>;
export type ContractSafetyGateResultDto = ApiSchema<'ContractSafetyGateResultDto'>;
export type DataQualityExceptionDto = ApiSchema<'DataQualityExceptionDto'>;
export type CursorPageOfDataQualityExceptionDto = ApiSchema<'CursorPageOfDataQualityExceptionDto'>;
export type MigrationReconciliationScorecardDto = ApiSchema<'MigrationReconciliationScorecardDto'>;
export type ExecuteControlledCutoverRequest = ApiSchema<'ExecuteControlledCutoverRequest'>;

export function listContractStatuses() {
  return browserApiFetch<ReadonlyArray<ContractRegistryStatusDto>>('/api/v1/migration/contracts');
}

export function executeContractSafetyGate(payload: ApiSchema<'SafetyGateRequest'>) {
  return browserApiFetch<ContractSafetyGateResultDto>('/api/v1/migration/contracts/safety-gate', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'mig-gate'
  });
}

export function runWorkbookInventory(payload: ApiSchema<'InventoryRequest'>) {
  return browserApiFetch<ApiSchema<'WorkbookInventoryReportDto'>>('/api/v1/migration/contracts/inventory', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'mig-inv'
  });
}

export function runDataQualityProfiler(payload: ApiSchema<'QualityProfilerRequest'>) {
  return browserApiFetch<ApiSchema<'DataQualityProfileResultDto'>>(
    '/api/v1/migration/quality-exceptions/profile',
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'mig-profile'
    }
  );
}

export function listQualityExceptions(blockingOnly = false, cursor?: string) {
  const query = new URLSearchParams();
  if (blockingOnly) query.set('blockingOnly', 'true');
  if (cursor) query.set('cursor', cursor);
  const qs = query.toString();
  return browserApiFetch<CursorPageOfDataQualityExceptionDto>(
    `/api/v1/migration/quality-exceptions${qs ? `?${qs}` : ''}`
  );
}

export function triageQualityException(
  exceptionId: string,
  disposition: number,
  resolutionNotes: string,
  expectedRowVersion: number
) {
  return browserApiFetch<DataQualityExceptionDto>(
    `/api/v1/migration/quality-exceptions/${encodeURIComponent(exceptionId)}/triage`,
    {
      method: 'POST',
      body: { disposition, resolutionNotes, expectedRowVersion },
      idempotencyPrefix: 'mig-triage'
    }
  );
}

export function getMigrationReconciliationReport() {
  return browserApiFetch<ReadonlyArray<MigrationReconciliationScorecardDto>>(
    '/api/v1/migration/rehearsals'
  );
}

export function executeMigrationRehearsal(payload: ApiSchema<'ExecuteRehearsalRequest'>) {
  return browserApiFetch<MigrationReconciliationScorecardDto>('/api/v1/migration/rehearsals', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'mig-rehearsal'
  });
}

export function executeControlledCutover(payload: ExecuteControlledCutoverRequest) {
  return browserApiFetch<MigrationReconciliationScorecardDto>(
    '/api/v1/migration/rehearsals/cutover',
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'mig-cutover'
    }
  );
}
