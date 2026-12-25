import { AccessibleField } from '@/components/forms/accessible-field';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';

interface ControlledCutoverFieldsProps {
  readonly manifestHash?: string;
  readonly disabled: boolean;
  readonly isCuttingOver: boolean;
  readonly reason: string;
  readonly reasonError: string | null;
  readonly onReasonChange: (value: string) => void;
  readonly onExecute: () => void;
}

export function ControlledCutoverFields({
  manifestHash, disabled, isCuttingOver, reason, reasonError, onReasonChange, onExecute
}: ControlledCutoverFieldsProps) {
  return (
    <div
      style={{
        marginBlockStart: '1.25rem',
        paddingBlockStart: '1rem',
        borderBlockStart: '1px solid var(--border-subtle)'
      }}
    >
      <h3 style={{ margin: '0 0 0.5rem', fontSize: '1rem' }}>
        Step 4 — Execute Controlled Live Cutover
      </h3>
      <p style={{ margin: '0 0 0.75rem', fontSize: '0.875rem', color: 'var(--text-muted)' }}>
        Enabled only after a balanced <strong>Passed</strong> dry-run rehearsal with <strong>0</strong> blocking exceptions.
        Locked Manifest Hash: <code>{manifestHash ?? 'Run rehearsal first'}</code>
      </p>
      <AccessibleField
        id="mig-cutover-reason"
        label="Live Cutover Audit Reason"
        hint="Minimum 10 characters; recorded atomically with MigrationRun & SourceRecordProvenance"
        error={reasonError}
        required
      >
        {(aria) => (
          <Input
            {...aria}
            disabled={disabled}
            value={reason}
            onChange={(event) => onReasonChange(event.target.value)}
          />
        )}
      </AccessibleField>
      <div style={{ marginBlockStart: '0.75rem' }}>
        <Button
          type="button"
          variant="danger"
          disabled={disabled}
          onClick={onExecute}
        >
          {isCuttingOver ? 'Executing Live Cutover...' : '4. Execute Controlled Live Cutover'}
        </Button>
      </div>
    </div>
  );
}
