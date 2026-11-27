'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import {
  executeContractSafetyGate,
  executeMigrationRehearsal,
  type ContractSafetyGateResultDto,
  type MigrationReconciliationScorecardDto
} from '../../api/migration.client';

export interface ControlledSheetImportWizardProps {
  readonly onCompleted?: (scorecard: MigrationReconciliationScorecardDto) => void;
}

export function ControlledSheetImportWizard({ onCompleted }: ControlledSheetImportWizardProps) {
  const [workbookId, setWorkbookId] = useState('eduquest-ops-master-v2');
  const [contractKey, setContractKey] = useState('ThirdPartyCompactV2');
  const [sourceRowCount, setSourceRowCount] = useState('10');
  const [stagedValidCount, setStagedValidCount] = useState('10');
  const [isDryRun, setIsDryRun] = useState(true);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [gateResult, setGateResult] = useState<ContractSafetyGateResultDto | null>(null);
  const [lastScorecard, setLastScorecard] = useState<MigrationReconciliationScorecardDto | null>(null);

  const handleRunSafetyGate = async () => {
    setApiError(null);
    try {
      const res = await executeContractSafetyGate({
        contractKey: contractKey.trim(),
        sheetTabName: contractKey.trim() === 'ThirdPartyLegacyV1' ? 'LegacyThirdPartyV1' : 'ThirdPartyServices',
        observedHeaders: ['ServiceBusinessId', 'ServiceName', 'Category', 'AccountIdentifier', 'IsSharedAccount', 'EmployeeBusinessId', 'AccessRole']
      });
      setGateResult(res);
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setApiError(null);
    try {
      const result = await executeMigrationRehearsal({
        workbookId: workbookId.trim(),
        contractKey: contractKey.trim(),
        manifestHash: 'sha256-rehearsal-manifest',
        isDryRun,
        sourceRowCount: Number(sourceRowCount),
        stagedValidCount: Number(stagedValidCount),
        quarantinedExceptionCount: 0,
        skippedEmptyCount: 0,
        provenanceSample: []
      });
      setLastScorecard(result);
      onCompleted?.(result);
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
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
        Controlled Sheet Migration Rehearsal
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

      <form onSubmit={handleSubmit}>
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(13rem, 1fr))', gap: '0 1rem' }}>
          <AccessibleField id="mig-wb" label="Workbook ID" required>
            {(p) => <Input {...p} name="workbookId" disableAutocorrect value={workbookId} onChange={(e) => setWorkbookId(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="mig-ck" label="Contract Key" required>
            {(p) => <Input {...p} name="contractKey" disableAutocorrect value={contractKey} onChange={(e) => setContractKey(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="mig-src" label="Source Row Count" required>
            {(p) => <Input {...p} name="sourceRowCount" inputMode="numeric" value={sourceRowCount} onChange={(e) => setSourceRowCount(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="mig-stg" label="Staged Valid Count" required>
            {(p) => <Input {...p} name="stagedValidCount" inputMode="numeric" value={stagedValidCount} onChange={(e) => setStagedValidCount(e.target.value)} required />}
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
          <Button type="button" onClick={() => void handleRunSafetyGate()}>
            1. Run Contract Safety Gate
          </Button>
          <Button type="submit" variant="primary">
            2. Execute Migration Rehearsal
          </Button>
        </div>
      </form>
    </section>
  );
}
