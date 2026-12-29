import type { BadgeTone } from '@/components/ui/badge';
import type { ContractSafetyGateResultDto, MigrationReconciliationScorecardDto } from '../api/migration.client';

export interface RehearsalInputs {
  readonly workbookId: string;
  readonly contractKey: string;
  readonly manifestHash: string;
  readonly sourceRowCount: string;
  readonly stagedValidCount: string;
  readonly quarantinedCount: string;
  readonly emptyCount: string;
}

export interface CutoverRequirement {
  readonly label: string;
  readonly met: boolean;
}

/** Row conservation: source = staged + quarantined + empty. Returns null until every count is entered. */
export function countDifference(inputs: RehearsalInputs): number | null {
  const counts = [inputs.sourceRowCount, inputs.stagedValidCount, inputs.quarantinedCount, inputs.emptyCount];
  if (counts.some((value) => !/^\d+$/.test(value.trim()))) return null;
  const [source, staged, quarantined, empty] = counts.map(Number);
  return source - staged - quarantined - empty;
}

export function runDifference(run: MigrationReconciliationScorecardDto): number {
  return Number(run.sourceRowCount) - Number(run.stagedValidCount)
    - Number(run.quarantinedExceptionCount) - Number(run.skippedEmptyCount);
}

export function runVerdict(run: MigrationReconciliationScorecardDto): { label: string; tone: BadgeTone } {
  switch (run.status) {
    case 'Passed':
      return { label: 'Passed', tone: 'success' };
    case 'FailedParityMismatch':
      return { label: 'Counts do not match', tone: 'danger' };
    case 'BlockedByQualityGates':
      return { label: 'Blocked by exceptions', tone: 'danger' };
    default:
      return { label: run.status, tone: 'warning' };
  }
}

function inputsMatchRun(inputs: RehearsalInputs, run: MigrationReconciliationScorecardDto, rehearsedContract: string) {
  return run.workbookId === inputs.workbookId.trim()
    && run.manifestHash === inputs.manifestHash.trim()
    && rehearsedContract === inputs.contractKey
    && Number(run.sourceRowCount) === Number(inputs.sourceRowCount)
    && Number(run.stagedValidCount) === Number(inputs.stagedValidCount)
    && Number(run.quarantinedExceptionCount) === Number(inputs.quarantinedCount)
    && Number(run.skippedEmptyCount) === Number(inputs.emptyCount);
}

/** What must hold before live cutover unlocks. The server enforces its own checks again on submit. */
export function cutoverRequirements(
  inputs: RehearsalInputs,
  run: MigrationReconciliationScorecardDto | null,
  rehearsedContract: string,
  gate: ContractSafetyGateResultDto | null
): ReadonlyArray<CutoverRequirement> {
  return [
    { label: 'Dry-run rehearsal passed', met: Boolean(run?.isDryRun && run.status === 'Passed') },
    { label: 'Every source row is accounted for', met: Boolean(run?.isCountEquationBalanced) },
    { label: 'No unresolved blocking exceptions', met: run !== null && Number(run.unresolvedBlockingCount ?? 0) === 0 },
    { label: 'Inputs unchanged since the rehearsal', met: run !== null && inputsMatchRun(inputs, run, rehearsedContract) },
    ...(gate ? [{ label: 'Contract safety gate allows this source', met: gate.safetyVerdict === 'ALLOW' }] : [])
  ];
}
