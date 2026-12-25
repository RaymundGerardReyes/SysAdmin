'use client';

import { useState, type FormEvent } from 'react';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { runDataQualityProfiler, runWorkbookInventory } from '../../api/migration.client';

const CONTRACT_OPTIONS = [
  { value: 'EmployeesV1', label: 'EmployeesV1' },
  { value: 'DepartmentsV1', label: 'DepartmentsV1' },
  { value: 'ApplicationUsersV1', label: 'ApplicationUsersV1' },
  { value: 'ThirdPartyCompactV2', label: 'ThirdPartyCompactV2' },
  { value: 'BillingMonitorV1', label: 'BillingMonitorV1' }
];

export function WorkbookDiagnosticsPanel() {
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
      setStatusMsg(
        `Inventory recorded for ${report.workbookId}: ${String(report.totalTabs)} tab(s), ${String(report.totalRows)} row(s)${first ? ` (${first.contractKey}: ${first.status})` : ''}.`
      );
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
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
      setStatusMsg(
        `Quality profiler recorded ${String(result.totalFindingsRecorded)} finding(s) — Gate verdict: ${result.gateVerdict} (Blocking: ${String(result.blockingCount)}, Warnings: ${String(result.warningCount)}).`
      );
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    } finally {
      setBusy(false);
    }
  };

  return (
    <section
      aria-labelledby="wb-diag-heading"
      style={{
        background: 'var(--surface-card)',
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.75rem',
        padding: '1.25rem',
        marginBlockEnd: '1.5rem'
      }}
    >
      <h2 id="wb-diag-heading" style={{ margin: '0 0 0.75rem', fontSize: '1.125rem' }}>
        Workbook Inventory &amp; Data Quality Profiler
      </h2>
      <UnderstandableErrorSummary error={apiError} />
      {statusMsg ? <AlertBanner tone="success" title={statusMsg} /> : null}

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(18rem, 1fr))', gap: '1.25rem' }}>
        <form onSubmit={handleInventory}>
          <h3 style={{ margin: '0 0 0.5rem', fontSize: '1rem' }}>1. Snapshot Tab Fingerprint</h3>
          <AccessibleField id="inv-wb" label="Workbook ID" required>
            {(p) => <Input {...p} name="workbookId" disableAutocorrect value={workbookId} onChange={(e) => setWorkbookId(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="inv-tab" label="Sheet Tab Name" required>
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
          <h3 style={{ margin: '0 0 0.5rem', fontSize: '1rem' }}>2. Record Data Quality Finding</h3>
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
