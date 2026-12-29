import type {
  ContractRegistryStatusDto, CursorPageOfDataQualityExceptionDto, MigrationReconciliationScorecardDto
} from '../api/migration.client';
import { CONTRACTS, contractStatus, expectedTab, isWrongTab } from '../contracts/contract-catalog';
import { runDifference } from '../rehearsals/cutover-policy';

export type StageState = 'done' | 'attention' | 'blocked' | 'waiting' | 'unknown';

export interface ReadinessStage {
  readonly id: 'contracts' | 'exceptions' | 'rehearsal' | 'approval' | 'cutover';
  readonly title: string;
  readonly state: StageState;
  readonly label: string;
  readonly detail: string;
  readonly action: { readonly label: string; readonly href: string };
}

export interface ReleaseReadiness {
  readonly headline: string;
  readonly tone: 'danger' | 'warning' | 'accent';
  readonly stages: ReadonlyArray<ReadinessStage>;
  readonly next: ReadinessStage;
}

/** `null` means the source could not be read, which is never treated as "nothing wrong". */
export interface ReadinessSources {
  readonly contracts: ReadonlyArray<ContractRegistryStatusDto> | null;
  readonly blockingExceptions: CursorPageOfDataQualityExceptionDto | null;
  readonly runs: ReadonlyArray<MigrationReconciliationScorecardDto> | null;
}

type Outcome = Pick<ReadinessStage, 'state' | 'label' | 'detail'>;

const unknown = (what: string): Outcome => ({
  state: 'unknown', label: 'Unavailable', detail: `${what} could not be loaded, so this step is not confirmed.`
});

function contractsOutcome(contracts: ReadinessSources['contracts']): Outcome {
  if (!contracts) return unknown('Contract checks');
  const known = CONTRACTS.map(({ key }) => ({ key, record: contracts.find((c) => c.contractKey === key) }));
  const blocked = known.filter(({ record }) => record && contractStatus(record.status).tone === 'danger');
  if (blocked.length) {
    return { state: 'blocked', label: 'Blocked',
      detail: `Headers no longer match for ${blocked.map((c) => c.key).join(', ')}.` };
  }
  const wrongTab = known.find(({ record }) => record && isWrongTab(record))?.record;
  if (wrongTab) {
    return { state: 'attention', label: 'Check source',
      detail: `${wrongTab.contractKey} was checked against the ${wrongTab.sheetTabName} tab. Check its ${expectedTab(wrongTab.contractKey)} tab to replace that result.` };
  }
  const missing = known.filter(({ record }) => record?.status !== 'Valid');
  if (!missing.length) return { state: 'done', label: 'Valid', detail: `All ${known.length} source contracts are valid.` };
  if (missing.length === known.length) {
    return { state: 'waiting', label: 'Not started', detail: 'No source contract has been validated yet.' };
  }
  return { state: 'attention', label: `${known.length - missing.length} of ${known.length} valid`,
    detail: `Still to validate: ${missing.map((c) => c.key).join(', ')}.` };
}

function exceptionsOutcome(page: ReadinessSources['blockingExceptions']): Outcome {
  if (!page) return unknown('Data quality exceptions');
  const count = page.items.length;
  if (count === 0) return { state: 'done', label: 'Clear', detail: 'No unresolved blocking exception is recorded.' };
  return { state: 'blocked', label: `${count}${page.hasMore ? '+' : ''} blocking`,
    detail: 'Each blocking row needs a recorded decision before a rehearsal can pass.' };
}

function rehearsalOutcome(runs: ReadinessSources['runs']): Outcome {
  if (!runs) return unknown('Rehearsal runs');
  const [run] = runs.filter((r) => r.isDryRun)
    .sort((a, b) => Date.parse(b.completedAtUtc ?? '') - Date.parse(a.completedAtUtc ?? ''));
  if (!run) return { state: 'waiting', label: 'Not started', detail: 'No dry-run rehearsal has been recorded.' };
  if (run.status === 'Passed') {
    return { state: 'done', label: 'Passed',
      detail: `The latest dry run accounts for all ${String(run.sourceRowCount)} source rows.` };
  }
  const off = Math.abs(runDifference(run));
  return { state: 'blocked', label: 'Did not pass', detail: off
    ? `The latest dry run is off by ${off} row${off === 1 ? '' : 's'}.`
    : `The latest dry run had ${String(run.unresolvedBlockingCount)} unresolved blocking exceptions.` };
}

function cutoverOutcome(runs: ReadinessSources['runs'], prepared: boolean): Outcome {
  if (!runs) return unknown('Cutover runs');
  if (runs.some((r) => !r.isDryRun)) {
    return { state: 'attention', label: 'Review run',
      detail: 'A non-dry run is on record. Confirm its result with the business owners.' };
  }
  return prepared
    ? { state: 'waiting', label: 'After approval', detail: 'Run it once the client approval is signed.' }
    : { state: 'waiting', label: 'Locked', detail: 'Finish the earlier steps first.' };
}

export function deriveReleaseReadiness({ contracts, blockingExceptions, runs }: ReadinessSources): ReleaseReadiness {
  const checks: ReadonlyArray<ReadinessStage> = [
    { id: 'contracts', title: 'Source contracts', ...contractsOutcome(contracts),
      action: { label: 'Check contracts', href: '#contract-checks' } },
    { id: 'exceptions', title: 'Data exceptions', ...exceptionsOutcome(blockingExceptions),
      action: { label: 'Open exception queue', href: '/migration/quality-exceptions' } },
    { id: 'rehearsal', title: 'Dry-run rehearsal', ...rehearsalOutcome(runs),
      action: { label: 'Go to rehearsal', href: '#rehearsal' } }
  ];
  const prepared = checks.every((stage) => stage.state === 'done');
  const approval: ReadinessStage = {
    id: 'approval', title: 'Client approval', state: 'waiting', label: 'Not recorded here',
    detail: 'EduQuest does not store the G5 decision. Get it signed before cutover.',
    action: { label: 'Review release gates', href: '/migration?view=plan' }
  };
  const cutover: ReadinessStage = {
    id: 'cutover', title: 'Live cutover', ...cutoverOutcome(runs, prepared),
    action: { label: 'Go to cutover', href: '#cutover' }
  };

  const next = checks.find((s) => s.state === 'blocked') ?? checks.find((s) => s.state !== 'done') ?? approval;
  const stages = [...checks, approval, cutover];
  if (checks.some((s) => s.state === 'blocked')) {
    return { headline: 'Not ready for cutover', tone: 'danger', stages, next };
  }
  if (checks.some((s) => s.state === 'unknown')) {
    return { headline: 'Readiness cannot be confirmed', tone: 'warning', stages, next };
  }
  return prepared
    ? { headline: 'Checks complete, client approval still required', tone: 'accent', stages, next }
    : { headline: 'Preparation in progress', tone: 'warning', stages, next };
}
