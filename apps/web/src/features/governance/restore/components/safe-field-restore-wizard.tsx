'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { VersionDiffViewer, type DiffFieldViewModel } from '@/features/governance/audit/components/version-diff-viewer';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { executeSafeFieldRestore } from '../api/restore.client';
import { safeRestoreFormSchema } from '../schemas/safe-restore.schema';
import { RestoreConflictStep } from './restore-conflict-step';

export interface SafeFieldRestoreWizardProps {
  readonly entityType: string;
  readonly entityId: string;
  readonly targetVersionId: string;
  readonly targetVersionNumber: number;
  readonly currentLiveRowVersion: number;
  readonly currentLiveSnapshotJson: string;
  readonly diffs: ReadonlyArray<DiffFieldViewModel>;
  readonly onReloadLatest?: () => void;
}

export function SafeFieldRestoreWizard({
  entityType,
  entityId,
  targetVersionId,
  targetVersionNumber,
  currentLiveRowVersion,
  currentLiveSnapshotJson,
  diffs,
  onReloadLatest
}: SafeFieldRestoreWizardProps) {
  const [step, setStep] = useState<1 | 2>(1);
  const [selectedFields, setSelectedFields] = useState<string[]>([]);
  const [phrase, setPhrase] = useState('');
  const [reference, setReference] = useState('');
  const [confirmed, setConfirmed] = useState(false);
  const [saving, setSaving] = useState(false);
  const requiredPhrase = 'RESTORE SELECTED FIELDS';
  const [acknowledged, setAcknowledged] = useState(false);
  const [auditReason, setAuditReason] = useState('');
  const [validationError, setValidationError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [restoredFieldsResult, setRestoredFieldsResult] = useState<ReadonlyArray<string> | null>(null);

  const conflictingSelected = diffs
    .filter((d) => selectedFields.includes(d.fieldName) && d.statusLabel === 'ConflictModifiedSinceTarget')
    .map((d) => d.fieldName);

  const toggleField = (fieldName: string) => {
    setSelectedFields((prev) =>
      prev.includes(fieldName) ? prev.filter((f) => f !== fieldName) : [...prev, fieldName]
    );
    setValidationError(null);
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (step !== 2 || saving || restoredFieldsResult) return;
    setValidationError(null);
    setApiError(null);

    const parsed = safeRestoreFormSchema.safeParse({
      targetVersionId,
      expectedLiveRowVersion: currentLiveRowVersion,
      fieldMask: selectedFields,
      auditReason,
      acknowledgeConflicts: acknowledged
    });

    if (!parsed.success) {
      setValidationError(parsed.error.issues[0]?.message ?? 'Invalid restore input.');
      return;
    }

    if (conflictingSelected.length > 0 && !acknowledged) {
      setValidationError('Acknowledge live field conflicts or deselect conflicting fields before restoring.');
      return;
    }

    if (!confirmed || !reference.trim() || phrase !== requiredPhrase) {
      setValidationError('Enter the review reference, type the confirmation phrase and acknowledge the selected fields.');
      return;
    }
    const reason = '[' + reference.trim() + '] ' + auditReason.trim();
    if (reason.length > 500) {
      setValidationError('Shorten the combined reference and reason to 500 characters or fewer.');
      return;
    }
    setSaving(true);
    try {
      const result = await executeSafeFieldRestore({
        targetVersionId,
        expectedLiveRowVersion: currentLiveRowVersion,
        fieldMask: selectedFields,
        auditReason: reason,
        expectedLiveSnapshotJson: currentLiveSnapshotJson
      });
      setRestoredFieldsResult(result.restoredFields);
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
      else setValidationError("Unable to confirm the restore. Check the audit trail before retrying.");
    } finally {
      setSaving(false);
    }
  };

  return (
    <section className="eq-panel">
      <nav aria-label="Progress" style={{ marginBlockEnd: '1rem' }}>
        <ol style={{ display: 'flex', gap: '1rem', listStyle: 'none', padding: 0, margin: 0 }}>
          <li aria-current={step === 1 ? 'step' : undefined} style={{ fontWeight: step === 1 ? 700 : 400 }}>
            Step 1: Select Field Mask
          </li>
          <li aria-current={step === 2 ? 'step' : undefined} style={{ fontWeight: step === 2 ? 700 : 400 }}>
            Step 2: Conflict Check & Audited Commit
          </li>
        </ol>
      </nav>

      <UnderstandableErrorSummary error={apiError} />
      {validationError ? <AlertBanner tone="danger" title={validationError} /> : null}
      {restoredFieldsResult ? (
        <AlertBanner tone="success" title={`Safe Restore Applied to ${entityType} (${entityId})`}>
          Restored fields in a new version: <code>{restoredFieldsResult.join(', ')}</code>
        </AlertBanner>
      ) : null}

      {!restoredFieldsResult && <form onSubmit={handleSubmit}>
        <div hidden={step !== 1}>
          <VersionDiffViewer
            entityType={entityType}
            targetVersionNumber={targetVersionNumber}
            currentLiveRowVersion={currentLiveRowVersion}
            diffs={diffs}
            selectedFields={selectedFields}
            onToggleField={toggleField}
          />
          <div style={{ marginBlockStart: '1rem', display: 'flex', justifyContent: 'flex-end' }}>
            <Button
              type="button"
              variant="primary"
              onClick={() => {
                if (selectedFields.length === 0) {
                  setValidationError('Select at least one restorable field before continuing.');
                  return;
                }
                setValidationError(null);
                setStep(2);
              }}
            >
              Review Conflicts & Reason
            </Button>
          </div>
        </div>

        <div hidden={step !== 2}>
          <OptimisticVersionGuard
            expectedRowVersion={currentLiveRowVersion}
            hasConflict={Boolean(apiError?.isConcurrencyConflict)}
            onReloadLatest={() => onReloadLatest?.()}
          />
          <RestoreConflictStep
            conflictingFields={conflictingSelected}
            acknowledged={acknowledged}
            onAcknowledgeChange={setAcknowledged}
          />
          <p className="my-3">Restore from v{targetVersionNumber} · <strong>{selectedFields.join(', ')}</strong></p>
          <AccessibleField id="review-reference" label="Review reference" required>
            {(props) => <Input {...props} value={reference} onChange={(e) => setReference(e.target.value)} />}
          </AccessibleField>
          <AccessibleField
            id="safe-restore-reason"
            label="Mandatory Audit Reason"
            hint="Recorded permanently in governance.audit_events without deleting intermediate history."
            required
          >
            {(ariaProps) => (
              <Input
                {...ariaProps}
                name="auditReason"
                value={auditReason}
                onChange={(e) => setAuditReason(e.target.value)}
                required
              />
            )}
          </AccessibleField>
          <AccessibleField id="restore-phrase" label={'Type ' + requiredPhrase} required>
            {(props) => <Input {...props} autoComplete="off" value={phrase} onChange={(e) => setPhrase(e.target.value)} />}
          </AccessibleField>
          <label className="mb-5 flex items-start gap-2">
            <input type="checkbox" checked={confirmed} onChange={(e) => setConfirmed(e.target.checked)} />
            I reviewed the selected fields and authorize a new version of this record.
          </label>
          <div className="flex flex-wrap justify-between gap-3">
            <Button type="button" disabled={saving} onClick={() => {
              setConfirmed(false); setAcknowledged(false); setPhrase(''); setValidationError(null); setStep(1);
            }}>
              Previous Step
            </Button>
            <Button type="submit" variant="primary" disabled={saving}>
              Execute Safe Field Restore
            </Button>
          </div>
        </div>
      </form>}
    </section>
  );
}
