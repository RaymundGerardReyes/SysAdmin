'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  executeContractSafetyGate,
  executeControlledCutover,
  executeMigrationRehearsal,
  type ContractSafetyGateResultDto,
  type MigrationReconciliationScorecardDto
} from '../../api/migration.client';

import { ControlledCutoverFields } from './controlled-cutover-fields';

export interface ControlledSheetImportWizardProps {
  readonly onCompleted?: (scorecard: MigrationReconciliationScorecardDto) => void;
}

export function ControlledSheetImportWizard({ onCompleted }: ControlledSheetImportWizardProps) {
  const [workbookId, setWorkbookId] = useState('');
  const [contractKey, setContractKey] = useState('ThirdPartyCompactV2');
  const [manifestHash, setManifestHash] = useState('');
  const [sourceRowCount, setSourceRowCount] = useState('');
  const [stagedValidCount, setStagedValidCount] = useState('');
  const [quarantinedCount, setQuarantinedCount] = useState('');
  const [emptyCount, setEmptyCount] = useState('');
  const [sheetTabName, setSheetTabName] = useState('');
  const [sheetHeaders, setSheetHeaders] = useState('');
  const [rehearsedContract, setRehearsedContract] = useState('');
  const [isDryRun, setIsDryRun] = useState(true);
  const [cutoverAuditReason, setCutoverAuditReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [isCuttingOver, setIsCuttingOver] = useState(false);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [gateResult, setGateResult] = useState<ContractSafetyGateResultDto | null>(null);
  const [lastScorecard, setLastScorecard] = useState<MigrationReconciliationScorecardDto | null>(null);
  const [cutoverScorecard, setCutoverScorecard] = useState<MigrationReconciliationScorecardDto | null>(null);

  const isCutoverEligible = Boolean(
    lastScorecard &&
      lastScorecard.workbookId === workbookId.trim() &&
      lastScorecard.manifestHash === manifestHash.trim() &&
      rehearsedContract === contractKey.trim() &&
      lastScorecard.isDryRun &&
      lastScorecard.status === 'Passed' &&
      lastScorecard.isCountEquationBalanced &&
      Number(lastScorecard.unresolvedBlockingCount ?? 0) === 0
  );

  const handleRunSafetyGate = async () => {
    setApiError(null);
    try {
      const res = await executeContractSafetyGate({
        contractKey: contractKey.trim(),
        sheetTabName: sheetTabName.trim(),
        observedHeaders: sheetHeaders.split(',').map((header) => header.trim()).filter(Boolean)
      });
      setGateResult(res);
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setApiError(null);
    setCutoverScorecard(null);
    try {
      const result = await executeMigrationRehearsal({
        workbookId: workbookId.trim(),
        contractKey: contractKey.trim(),
        manifestHash: manifestHash.trim(),
        isDryRun,
        sourceRowCount: Number(sourceRowCount),
        stagedValidCount: Number(stagedValidCount),
        quarantinedExceptionCount: Number(quarantinedCount),
        skippedEmptyCount: Number(emptyCount),
        provenanceSample: []
      });
      setLastScorecard(result);
      setRehearsedContract(contractKey.trim());
      onCompleted?.(result);
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  const handleExecuteCutover = async () => {
    if (!lastScorecard || !isCutoverEligible || isCuttingOver) return;

    const reason = cutoverAuditReason.trim();
    if (reason.length < 10) {
      setReasonError('Enter an audit reason of at least 10 characters before executing live cutover.');
      return;
    }

    setReasonError(null);
    setApiError(null);
    setIsCuttingOver(true);
    try {
      const res = await executeControlledCutover({
        workbookId: lastScorecard.workbookId,
        contractKey: contractKey.trim(),
        manifestHash: lastScorecard.manifestHash,
        auditReason: reason
      });
      setCutoverScorecard(res);
      setCutoverAuditReason('');
      onCompleted?.(res);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to execute controlled live cutover.' }, 500)
      );
    } finally {
      setIsCuttingOver(false);
    }
  };

  return (
    <section
      style={{
        background: 'var(--surface-card)',
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.75rem',
        padding: '1.25rem',
        marginBlockEnd: '1.5rem'
      }}
    >
      <h2 style={{ margin: '0 0 1rem', fontSize: '1.125rem' }}>
        Controlled Sheet Migration Rehearsal &amp; Live Cutover
      </h2>
      <UnderstandableErrorSummary error={apiError} />
      {gateResult ? (
        <AlertBanner
          tone={gateResult.safetyVerdict === 'ALLOW' ? 'success' : 'danger'}
          title={`Contract Safety Gate: ${gateResult.safetyVerdict} (${gateResult.contractKey})`}
        >
          {gateResult.message}
        </AlertBanner>
      ) : null}
      {lastScorecard ? (
        <AlertBanner
          tone={lastScorecard.status === 'Passed' ? 'success' : 'warning'}
          title={`Rehearsal ${lastScorecard.status}: ${lastScorecard.runId}`}
        >
          {lastScorecard.summaryNotes}
        </AlertBanner>
      ) : null}
      {cutoverScorecard ? (
        <AlertBanner
          tone="success"
          title={`Live Cutover ${cutoverScorecard.status}: ${cutoverScorecard.runId}`}
        >
          Committed {String(cutoverScorecard.stagedValidCount)} record(s) from manifest{' '}
          <code>{cutoverScorecard.manifestHash}</code>.
        </AlertBanner>
      ) : null}

      <form onSubmit={handleSubmit}>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(13rem, 1fr))', gap: '0 1rem' }}>
          <AccessibleField id="mig-wb" label="Workbook ID" required>
            {(p) => <Input {...p} name="workbookId" disableAutocorrect value={workbookId} onChange={(e) => setWorkbookId(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="mig-ck" label="Contract Key" required>
            {(p) => <Input {...p} name="contractKey" disableAutocorrect value={contractKey} onChange={(e) => setContractKey(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="mig-mh" label="Manifest Hash" required>
            {(p) => <Input {...p} name="manifestHash" disableAutocorrect placeholder="sha256-..." value={manifestHash} onChange={(e) => setManifestHash(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="mig-src" label="Source Row Count" required>
            {(p) => <Input {...p} name="sourceRowCount" type="number" min={0} step={1} value={sourceRowCount} onChange={(e) => setSourceRowCount(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="mig-stg" label="Staged Valid Count" required>
            {(p) => <Input {...p} name="stagedValidCount" type="number" min={0} step={1} value={stagedValidCount} onChange={(e) => setStagedValidCount(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="mig-quarantined" label="Quarantined Row Count" required>
            {(p) => <Input {...p} type="number" min={0} step={1} value={quarantinedCount} onChange={(e) => setQuarantinedCount(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="mig-empty" label="Skipped Empty Row Count" required>
            {(p) => <Input {...p} type="number" min={0} step={1} value={emptyCount} onChange={(e) => setEmptyCount(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="mig-tab" label="Safety Gate Sheet Tab">
            {(p) => <Input {...p} value={sheetTabName} onChange={(e) => setSheetTabName(e.target.value)} />}
          </AccessibleField>
          <AccessibleField id="mig-headers" label="Safety Gate Observed Headers (comma-separated)">
            {(p) => <Input {...p} value={sheetHeaders} onChange={(e) => setSheetHeaders(e.target.value)} />}
          </AccessibleField>
        </div>

        <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBlockEnd: '1rem' }}>
          <input
            id="mig-dry-run"
            type="checkbox"
            checked={isDryRun}
            onChange={(e) => setIsDryRun(e.target.checked)}
          />
          <label htmlFor="mig-dry-run">Dry-run verification only (no production writes)</label>
        </div>

        <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
          <Button
            type="button"
            onClick={() => void handleRunSafetyGate()}
            disabled={!contractKey.trim() || !sheetTabName.trim() || !sheetHeaders.split(',').some((header) => header.trim())}
          >
            1. Run Contract Safety Gate
          </Button>
          <Button type="submit" variant="primary">
            2. Execute Migration Rehearsal
          </Button>
        </div>
      </form>

      <ControlledCutoverFields
        manifestHash={lastScorecard?.manifestHash}
        disabled={!isCutoverEligible || isCuttingOver}
        isCuttingOver={isCuttingOver}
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
