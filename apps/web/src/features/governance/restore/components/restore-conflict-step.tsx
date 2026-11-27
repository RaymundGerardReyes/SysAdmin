import { AlertBanner } from '@/components/ui/alert-banner';

export interface RestoreConflictStepProps {
  readonly conflictingFields: ReadonlyArray<string>;
  readonly acknowledged: boolean;
  readonly onAcknowledgeChange: (next: boolean) => void;
}

export function RestoreConflictStep({
  conflictingFields,
  acknowledged,
  onAcknowledgeChange
}: RestoreConflictStepProps) {
  if (conflictingFields.length === 0) {
    return (
      <AlertBanner tone="success" title="No Concurrent Field Conflicts">
        None of the selected fields have diverged unexpectedly since the baseline snapshot.
      </AlertBanner>
    );
  }

  return (
    <AlertBanner tone="warning" title="Live Divergence Detected on Selected Fields">
      <p style={{ margin: '0.25rem 0 0.75rem' }}>
        The following fields were modified after the target version: <code>{conflictingFields.join(', ')}</code>.
      </p>
      <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
        <input
          id="ack-restore-conflicts"
          type="checkbox"
          checked={acknowledged}
          onChange={(e) => onAcknowledgeChange(e.target.checked)}
        />
        <label htmlFor="ack-restore-conflicts">
          I have reviewed the live values and intentionally overwrite these fields in an audited new version.
        </label>
      </div>
    </AlertBanner>
  );
}
