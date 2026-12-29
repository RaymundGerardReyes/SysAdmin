'use client';

import { useState, type FormEvent } from 'react';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { runDataQualityProfiler, runWorkbookInventory } from '../../api/migration.client';
import { CONTRACT_OPTIONS, contractStatus, expectedTab } from '../contract-catalog';

export interface WorkbookDiagnosticsPanelProps {
  readonly onRecorded?: () => void;
}

const toUiError = (err: unknown, fallback: string) =>
  err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: fallback }, 500);

export function WorkbookDiagnosticsPanel({ onRecorded }: WorkbookDiagnosticsPanelProps) {
  const [workbookId, setWorkbookId] = useState('');
  const [tabName, setTabName] = useState('');
  const [contractKey, setContractKey] = useState('EmployeesV1');
  const [headersCsv, setHeadersCsv] = useState('');
  const [rowCount, setRowCount] = useState('');

  const [ruleCode, setRuleCode] = useState('');
  const [fieldName, setFieldName] = useState('');
  const [description, setDescription] = useState('');
  const [sourceRowNumber, setSourceRowNumber] = useState('');
  const [sourceSheetName, setSourceSheetName] = useState('');
  const [isBlocking, setIsBlocking] = useState(true);

  const [busy, setBusy] = useState(false);
  const [statusMsg, setStatusMsg] = useState<string | null>(null);
  const [statusTone, setStatusTone] = useState<'success' | 'warning' | 'danger'>('success');
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleInventory = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setApiError(null);
    setStatusMsg(null);
    try {
      const headers = headersCsv.split(',').map((h) => h.trim()).filter(Boolean);
      const report = await runWorkbookInventory({
        workbookId: workbookId.trim(),
        tabs: [{ tabName: tabName.trim(), contractKey, headers, nonEmptyRowCount: Number(rowCount) }]
      });
      const first = report.tabs[0];
      const verdict = first ? contractStatus(first.status) : null;
      setStatusTone(verdict?.tone === 'danger' || verdict?.tone === 'warning' ? verdict.tone : 'success');
      setStatusMsg(
        `Inventory recorded for ${report.workbookId}: ${String(report.totalTabs)} tab(s), ${String(report.totalRows)} row(s)${first ? ` (${first.contractKey}: ${verdict?.label ?? first.status})` : ''}.`
      );
      onRecorded?.();
    } catch (err) {
      setApiError(toUiError(err, 'The inventory could not be recorded.'));
    } finally {
      setBusy(false);
    }
  };

  const handleProfile = async (e: FormEvent) => {
    e.preventDefault();
    setBusy(true);
    setApiError(null);
    setStatusMsg(null);
    try {
      const result = await runDataQualityProfiler({
        migrationRunId: null,
        findings: [
          {
            ruleCode: ruleCode.trim(),
            severity: isBlocking ? 'Blocking' : 'Warning',
            sourceSheetName: sourceSheetName.trim(),
            sourceRowNumber: Number(sourceRowNumber),
            sourceBusinessKey: null,
            fieldName: fieldName.trim(),
            description: description.trim(),
            isBlocking
          }
        ]
      });
      setStatusTone(result.gateVerdict === 'BLOCK' ? 'warning' : 'success');
      setStatusMsg(
        `Quality profiler recorded ${String(result.totalFindingsRecorded)} finding(s) — Gate verdict: ${result.gateVerdict} (Blocking: ${String(result.blockingCount)}, Warnings: ${String(result.warningCount)}).`
      );
      onRecorded?.();
    } catch (err) {
      setApiError(toUiError(err, 'The finding could not be recorded.'));
    } finally {
      setBusy(false);
    }
  };

  return (
    <section
      aria-labelledby="wb-diag-heading"
      className="border-t border-border-subtle pt-5"
    >
      <h3 id="wb-diag-heading" className="mb-4 text-base font-semibold">
        Workbook Inventory &amp; Data Quality Profiler
      </h3>
      <UnderstandableErrorSummary error={apiError} />
      {statusMsg ? <AlertBanner tone={statusTone} title={statusMsg} /> : null}

      <div className="grid gap-8 lg:grid-cols-2">
        <form onSubmit={handleInventory}>
          <h4 className="mb-3 font-semibold">1. Snapshot Tab Fingerprint</h4>
          <AccessibleField id="inv-wb" label="Workbook ID" required>
            {(p) => <Input {...p} name="workbookId" disableAutocorrect value={workbookId} onChange={(e) => setWorkbookId(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="inv-tab" label="Sheet Tab Name" hint={`${contractKey} reads the ${expectedTab(contractKey)} tab. Checking it replaces any earlier result.`} required>
            {(p) => <Input {...p} name="tabName" value={tabName} onChange={(e) => setTabName(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="inv-key" label="Schema Contract" required>
            {(p) => <Select {...p} name="contractKey" value={contractKey} onChange={(e) => setContractKey(e.target.value)} options={CONTRACT_OPTIONS} />}
          </AccessibleField>
          <AccessibleField id="inv-headers" label="Observed Headers (comma-separated)" required>
            {(p) => <Input {...p} name="headersCsv" value={headersCsv} onChange={(e) => setHeadersCsv(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="inv-rows" label="Non-Empty Row Count" required>
            {(p) => <Input {...p} name="rowCount" type="number" min={0} step={1} value={rowCount} onChange={(e) => setRowCount(e.target.value)} required />}
          </AccessibleField>
          <Button type="submit" variant="primary" disabled={busy}>Run Workbook Inventory</Button>
        </form>

        <form onSubmit={handleProfile}>
          <h4 className="mb-3 font-semibold">2. Record Data Quality Finding</h4>
          <AccessibleField id="prof-rule" label="Quality Rule Code" required>
            {(p) => <Input {...p} name="ruleCode" disableAutocorrect value={ruleCode} onChange={(e) => setRuleCode(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="prof-field" label="Field Name" required>
            {(p) => <Input {...p} name="fieldName" value={fieldName} onChange={(e) => setFieldName(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="prof-sheet" label="Source Sheet Name" required>
            {(p) => <Input {...p} name="sourceSheetName" value={sourceSheetName} onChange={(e) => setSourceSheetName(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="prof-row" label="Source Row Number" required>
            {(p) => <Input {...p} name="sourceRowNumber" type="number" min={1} step={1} value={sourceRowNumber} onChange={(e) => setSourceRowNumber(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="prof-desc" label="Finding Description" required>
            {(p) => <Input {...p} name="description" value={description} onChange={(e) => setDescription(e.target.value)} required />}
          </AccessibleField>
          <label style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBlockEnd: '0.75rem', fontSize: '0.875rem' }}>
            <input type="checkbox" checked={isBlocking} onChange={(e) => setIsBlocking(e.target.checked)} />
            Mark as Blocking Cutover Exception
          </label>
          <Button type="submit" disabled={busy}>Run Data Quality Profiler</Button>
        </form>
      </div>
    </section>
  );
}
