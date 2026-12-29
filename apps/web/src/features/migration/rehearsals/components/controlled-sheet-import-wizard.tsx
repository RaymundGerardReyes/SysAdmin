'use client';

import { useState, type FormEvent } from 'react';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  executeContractSafetyGate,
  executeControlledCutover,
  executeMigrationRehearsal,
  type ContractSafetyGateResultDto,
  type MigrationReconciliationScorecardDto
} from '../../api/migration.client';
import { cutoverRequirements, runVerdict, type RehearsalInputs } from '../cutover-policy';
import { ControlledCutoverFields } from './controlled-cutover-fields';
import { CountFields, GateFields, SourceFields } from './rehearsal-fields';
import { RehearsalStep, RowBalance } from './rehearsal-step';

export interface ControlledSheetImportWizardProps {
  readonly onCompleted?: (scorecard: MigrationReconciliationScorecardDto) => void;
  readonly onGateEvaluated?: (result: ContractSafetyGateResultDto) => void;
}

const EMPTY_INPUTS: RehearsalInputs = {
  workbookId: '', contractKey: 'ThirdPartyCompactV2', manifestHash: '',
  sourceRowCount: '', stagedValidCount: '', quarantinedCount: '', emptyCount: ''
};

const toUiError = (err: unknown, fallback: string) =>
  err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: fallback }, 500);

export function ControlledSheetImportWizard({ onCompleted, onGateEvaluated }: ControlledSheetImportWizardProps) {
  const [inputs, setInputs] = useState(EMPTY_INPUTS);
  const [sheetTabName, setSheetTabName] = useState('');
  const [sheetHeaders, setSheetHeaders] = useState('');
  const [rehearsedContract, setRehearsedContract] = useState('');
  const [cutoverAuditReason, setCutoverAuditReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [busy, setBusy] = useState<'gate' | 'rehearsal' | 'cutover' | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [gateResult, setGateResult] = useState<ContractSafetyGateResultDto | null>(null);
  const [lastScorecard, setLastScorecard] = useState<MigrationReconciliationScorecardDto | null>(null);
  const [cutoverScorecard, setCutoverScorecard] = useState<MigrationReconciliationScorecardDto | null>(null);

  const requirements = cutoverRequirements(inputs, lastScorecard, rehearsedContract, gateResult);
  const observedHeaders = sheetHeaders.split(',').map((header) => header.trim()).filter(Boolean);

  const updateInputs = (patch: Partial<RehearsalInputs>) => {
    setInputs((current) => ({ ...current, ...patch }));
    // A gate verdict only describes the contract it was run for.
    if (patch.contractKey) setGateResult(null);
  };

  const handleRunSafetyGate = async () => {
    if (busy) return;
    setBusy('gate');
    setApiError(null);
    setGateResult(null);
    try {
      const res = await executeContractSafetyGate({
        contractKey: inputs.contractKey, sheetTabName: sheetTabName.trim(), observedHeaders
      });
      setGateResult(res);
      onGateEvaluated?.(res);
    } catch (err) {
      setApiError(toUiError(err, 'The contract safety gate could not be run.'));
    } finally {
      setBusy(null);
    }
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (busy) return;
    setBusy('rehearsal');
    setApiError(null);
    setCutoverScorecard(null);
    try {
      const result = await executeMigrationRehearsal({
        workbookId: inputs.workbookId.trim(),
        contractKey: inputs.contractKey,
        manifestHash: inputs.manifestHash.trim(),
        // A rehearsal never writes business records. Only step 4 commits.
        isDryRun: true,
        sourceRowCount: Number(inputs.sourceRowCount),
        stagedValidCount: Number(inputs.stagedValidCount),
        quarantinedExceptionCount: Number(inputs.quarantinedCount),
        skippedEmptyCount: Number(inputs.emptyCount),
        provenanceSample: []
      });
      setLastScorecard(result);
      setRehearsedContract(inputs.contractKey);
      onCompleted?.(result);
    } catch (err) {
      setApiError(toUiError(err, 'The rehearsal could not be recorded.'));
    } finally {
      setBusy(null);
    }
  };

  const handleExecuteCutover = async () => {
    if (!lastScorecard || busy || !requirements.every((requirement) => requirement.met)) return;

    const reason = cutoverAuditReason.trim();
    if (reason.length < 10) {
      setReasonError('Enter an audit reason of at least 10 characters before executing live cutover.');
      return;
    }

    setReasonError(null);
    setApiError(null);
    setBusy('cutover');
    try {
      const res = await executeControlledCutover({
        workbookId: lastScorecard.workbookId,
        contractKey: rehearsedContract,
        manifestHash: lastScorecard.manifestHash,
        auditReason: reason
      });
      setCutoverScorecard(res);
      setCutoverAuditReason('');
      onCompleted?.(res);
    } catch (err) {
      setApiError(toUiError(err, 'Failed to execute controlled live cutover.'));
    } finally {
      setBusy(null);
    }
  };

  const gateAllowed = gateResult?.safetyVerdict === 'ALLOW';
  return (
    <section id="rehearsal" className="eq-panel" aria-labelledby="rehearsal-heading">
      <h2 id="rehearsal-heading">Controlled Sheet Migration Rehearsal &amp; Live Cutover</h2>
      <p className="mt-1 mb-5 text-text-muted">
        Work through the four steps in order. Steps 1 and 2 never write business records.
      </p>
      <UnderstandableErrorSummary error={apiError} />
      {cutoverScorecard ? (
        <AlertBanner tone="success" title={`Live Cutover ${cutoverScorecard.status}: ${cutoverScorecard.runId}`}>
          Committed {String(cutoverScorecard.stagedValidCount)} record(s) from manifest{' '}
          <code>{cutoverScorecard.manifestHash}</code>.
        </AlertBanner>
      ) : null}

      <form onSubmit={handleSubmit}>
        <SourceFields inputs={inputs} onChange={updateInputs} />
        <RehearsalStep step={1} title="Contract safety gate"
          description="Confirms the sheet still has the columns this contract expects."
          status={gateResult
            ? { label: gateAllowed ? 'Allowed' : 'Blocked', tone: gateAllowed ? 'success' : 'danger' }
            : undefined}>
          <GateFields contractKey={inputs.contractKey} tab={sheetTabName} headers={sheetHeaders}
            onTabChange={(value) => { setSheetTabName(value); setGateResult(null); }}
            onHeadersChange={(value) => { setSheetHeaders(value); setGateResult(null); }} />
          {gateResult ? (
            <AlertBanner tone={gateAllowed ? 'success' : 'danger'}
              title={`Contract Safety Gate: ${gateResult.safetyVerdict} (${gateResult.contractKey})`}>
              {gateResult.message}
            </AlertBanner>
          ) : null}
          <Button type="button" onClick={() => void handleRunSafetyGate()}
            disabled={busy !== null || !sheetTabName.trim() || observedHeaders.length === 0}>
            {busy === 'gate' ? 'Checking Contract...' : '1. Run Contract Safety Gate'}
          </Button>
        </RehearsalStep>

        <RehearsalStep step={2} title="Dry-run rehearsal"
          description="Records the row counts as evidence. Nothing is imported."
          status={lastScorecard ? runVerdict(lastScorecard) : undefined}>
          <CountFields inputs={inputs} onChange={updateInputs} />
          <RowBalance inputs={inputs} />
          {lastScorecard ? (
            <AlertBanner tone={lastScorecard.status === 'Passed' ? 'success' : 'warning'}
              title={`Rehearsal ${lastScorecard.status}: ${lastScorecard.runId}`}>
              {lastScorecard.summaryNotes}
            </AlertBanner>
          ) : null}
          <Button type="submit" variant="primary" disabled={busy !== null}>
            {busy === 'rehearsal' ? 'Recording Rehearsal...' : '2. Execute Migration Rehearsal'}
          </Button>
        </RehearsalStep>
      </form>

      <ControlledCutoverFields
        manifestHash={lastScorecard?.manifestHash}
        requirements={requirements}
        isCuttingOver={busy === 'cutover'}
        reason={cutoverAuditReason}
        reasonError={reasonError}
        onReasonChange={(value) => {
          setCutoverAuditReason(value);
          if (reasonError) setReasonError(null);
        }}
        onExecute={() => void handleExecuteCutover()}
      />
    </section>
  );
}
