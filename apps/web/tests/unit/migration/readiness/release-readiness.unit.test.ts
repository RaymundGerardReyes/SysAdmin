import { describe, expect, it } from 'vitest';
import type { MigrationReconciliationScorecardDto } from '@/features/migration/api/migration.client';
import { contractStatus, CONTRACTS } from '@/features/migration/contracts/contract-catalog';
import { deriveReleaseReadiness } from '@/features/migration/readiness/release-readiness';
import { countDifference, cutoverRequirements, type RehearsalInputs } from '@/features/migration/rehearsals/cutover-policy';

const contracts = CONTRACTS.map(({ key, tab }) => ({
  contractKey: key, sheetTabName: tab, contractVersion: 'v1', expectedFingerprint: 'a', observedFingerprint: 'a',
  status: 'Valid', evaluatedAtUtc: '2026-12-06T00:00:00Z'
}));
const run: MigrationReconciliationScorecardDto = {
  runId: 'run-1', workbookId: 'wb', manifestHash: 'sha', isDryRun: true, sourceRowCount: 67, stagedValidCount: 60,
  quarantinedExceptionCount: 7, skippedEmptyCount: 0, unresolvedBlockingCount: 0, isCountEquationBalanced: true,
  status: 'Passed', summaryNotes: '', startedAtUtc: '2026-12-06T00:00:00Z', completedAtUtc: '2026-12-06T00:00:00Z'
};
const none = { items: [], nextCursor: null, hasMore: false };
const exception = {
  id: 'e1', migrationRunId: null, ruleCode: 'DUPLICATE_ID', severity: 'Blocking', sourceSheetName: 'Employees',
  sourceRowNumber: 4, sourceBusinessKey: null, fieldName: 'id', description: '', isBlocking: true,
  disposition: 'Blocking', resolutionNotes: null, resolvedAtUtc: null, rowVersion: 1
};
const ready = { contracts, blockingExceptions: none, runs: [run] };
const stage = (result: ReturnType<typeof deriveReleaseReadiness>, id: string) => result.stages.find((s) => s.id === id)!;

describe('deriveReleaseReadiness', () => {
  it('still requires client approval when every recorded check passes', () => {
    const result = deriveReleaseReadiness(ready);
    expect(result.headline).toBe('Checks complete, client approval still required');
    expect(result.next.id).toBe('approval');
    expect(stage(result, 'cutover').label).toBe('After approval');
  });

  it('never reads an unavailable source as clear', () => {
    const result = deriveReleaseReadiness({ ...ready, blockingExceptions: null });
    expect(result.headline).toBe('Readiness cannot be confirmed');
    expect(stage(result, 'exceptions').state).toBe('unknown');
    expect(stage(result, 'cutover').label).toBe('Locked');
  });

  it('puts a blocker ahead of unfinished work', () => {
    const result = deriveReleaseReadiness({
      contracts: contracts.slice(0, 2), runs: [], blockingExceptions: { ...none, items: [exception], hasMore: true }
    });
    expect(result.headline).toBe('Not ready for cutover');
    expect(result.next.id).toBe('exceptions');
    expect(stage(result, 'exceptions').label).toBe('1+ blocking');
    expect(stage(result, 'contracts').label).toBe('2 of 5 valid');
  });

  it('flags a contract that was fingerprinted from another tab', () => {
    const result = deriveReleaseReadiness({
      ...ready, contracts: contracts.map((c) => c.contractKey === 'BillingMonitorV1' ? { ...c, sheetTabName: 'Employees', status: 'Unverified' } : c)
    });
    expect(stage(result, 'contracts')).toMatchObject({
      state: 'attention', label: 'Check source',
      detail: 'BillingMonitorV1 was checked against the Employees tab. Check its BillingMonitor tab to replace that result.'
    });
  });

  it('uses the latest dry run, whatever order the runs arrive in', () => {
    const failed = { ...run, runId: 'run-2', stagedValidCount: 58, isCountEquationBalanced: false,
      status: 'FailedParityMismatch', completedAtUtc: '2026-12-07T00:00:00Z' };
    const result = deriveReleaseReadiness({ ...ready, runs: [run, failed] });
    expect(stage(result, 'rehearsal')).toMatchObject({ state: 'blocked', detail: 'The latest dry run is off by 2 rows.' });
  });

  it('shows the server contract statuses with the right tone', () => {
    expect(contractStatus('Valid').tone).toBe('success');
    expect(contractStatus('DriftBlocked').tone).toBe('danger');
    expect(contractStatus('Unverified').tone).toBe('warning');
  });
});

describe('cutover policy', () => {
  const inputs: RehearsalInputs = { workbookId: 'wb', contractKey: 'EmployeesV1', manifestHash: 'sha',
    sourceRowCount: '67', stagedValidCount: '60', quarantinedCount: '7', emptyCount: '0' };
  const unmet = (...args: Parameters<typeof cutoverRequirements>) =>
    cutoverRequirements(...args).filter((r) => !r.met).map((r) => r.label);

  it('waits for all four counts before judging the balance', () => {
    expect(countDifference({ ...inputs, emptyCount: '' })).toBeNull();
    expect(countDifference(inputs)).toBe(0);
    expect(countDifference({ ...inputs, stagedValidCount: '62' })).toBe(-2);
  });

  it('locks again when an input changes or the gate blocks the contract', () => {
    expect(unmet(inputs, run, 'EmployeesV1', null)).toEqual([]);
    expect(unmet({ ...inputs, stagedValidCount: '61' }, run, 'EmployeesV1', null)).toEqual(['Inputs unchanged since the rehearsal']);
    const gate = { contractKey: 'EmployeesV1', sheetTabName: 'Employees', observedFingerprint: 'b', expectedFingerprint: 'a',
      status: 'DriftBlocked', safetyVerdict: 'BLOCK', message: '' };
    expect(unmet(inputs, run, 'EmployeesV1', gate)).toEqual(['Contract safety gate allows this source']);
    expect(unmet(inputs, null, '', null)).toHaveLength(4);
  });
});
