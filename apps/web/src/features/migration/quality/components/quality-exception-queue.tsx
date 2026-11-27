'use client';

import { useState, type FormEvent } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { triageQualityException, type DataQualityExceptionDto } from '../../api/migration.client';

export interface QualityExceptionQueueProps {
  readonly initialExceptions: ReadonlyArray<DataQualityExceptionDto>;
}

export function QualityExceptionQueue({ initialExceptions }: QualityExceptionQueueProps) {
  const [exceptions, setExceptions] =
    useState<ReadonlyArray<DataQualityExceptionDto>>(initialExceptions);
  const [triageTarget, setTriageTarget] = useState<DataQualityExceptionDto | null>(null);
  const [disposition, setDisposition] = useState('1');
  const [resolutionNotes, setResolutionNotes] = useState('');
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleTriage = async (e: FormEvent) => {
    e.preventDefault();
    if (!triageTarget) return;
    setApiError(null);
    try {
      const updated = await triageQualityException(
        triageTarget.id,
        Number(disposition),
        resolutionNotes.trim(),
        Number(triageTarget.rowVersion ?? 1)
      );
      setExceptions((prev) => prev.map((ex) => (ex.id === updated.id ? updated : ex)));
      setTriageTarget(null);
      setResolutionNotes('');
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <div>
      <UnderstandableErrorSummary error={apiError} />
      <DataTable
        caption="Quarantined Migration Data-Quality Exceptions"
        rows={exceptions}
        getRowKey={(ex) => ex.id}
        columns={[
          { key: 'rule', header: 'Rule', isRowHeader: true, render: (ex) => <code>{ex.ruleCode}</code> },
          { key: 'source', header: 'Source Location', render: (ex) => `${ex.sourceSheetName} #${String(ex.sourceRowNumber)}` },
          { key: 'field', header: 'Field', render: (ex) => ex.fieldName },
          { key: 'desc', header: 'Description', render: (ex) => ex.description },
          {
            key: 'blocking',
            header: 'Gate Impact',
            render: (ex) => (
              <Badge tone={ex.isBlocking ? 'danger' : 'warning'}>
                {ex.isBlocking ? 'Blocking' : 'Warning'}
              </Badge>
            )
          },
          { key: 'disposition', header: 'Disposition', render: (ex) => ex.disposition },
          {
            key: 'actions',
            header: 'Triage',
            render: (ex) => (
              <Button
                type="button"
                aria-label={`Triage exception ${ex.ruleCode} row ${String(ex.sourceRowNumber)}`}
                onClick={() => setTriageTarget(ex)}
              >
                Triage
              </Button>
            )
          }
        ]}
      />

      <Dialog
        open={triageTarget !== null}
        onClose={() => setTriageTarget(null)}
        title="Triage Data-Quality Exception"
        description={
          triageTarget
            ? `${triageTarget.ruleCode} — ${triageTarget.sourceSheetName} row ${String(triageTarget.sourceRowNumber)}`
            : undefined
        }
      >
        <form onSubmit={handleTriage}>
          <AccessibleField id="triage-disp" label="Disposition" required>
            {(p) => (
              <Select
                {...p}
                name="disposition"
                value={disposition}
                onChange={(e) => setDisposition(e.target.value)}
                options={[
                  { value: '1', label: 'CorrectedInSource' },
                  { value: '2', label: 'ApprovedOverride' },
                  { value: '3', label: 'ConfirmedQuarantined' }
                ]}
              />
            )}
          </AccessibleField>
          <AccessibleField id="triage-notes" label="Resolution Notes" required>
            {(p) => (
              <Input
                {...p}
                name="resolutionNotes"
                value={resolutionNotes}
                onChange={(e) => setResolutionNotes(e.target.value)}
                required
              />
            )}
          </AccessibleField>
          <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
            <Button type="button" onClick={() => setTriageTarget(null)}>
              Cancel
            </Button>
            <Button type="submit" variant="primary">
              Save Triage Decision
            </Button>
          </div>
        </form>
      </Dialog>
    </div>
  );
}
