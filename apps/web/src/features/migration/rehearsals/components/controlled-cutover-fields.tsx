import { AccessibleField } from '@/components/forms/accessible-field';
import { Button } from '@/components/ui/button';
import { Icon } from '@/components/ui/icon';
import { Input } from '@/components/ui/input';
import type { CutoverRequirement } from '../cutover-policy';
import { RehearsalStep } from './rehearsal-step';

interface ControlledCutoverFieldsProps {
  readonly manifestHash?: string;
  readonly requirements: ReadonlyArray<CutoverRequirement>;
  readonly isCuttingOver: boolean;
  readonly reason: string;
  readonly reasonError: string | null;
  readonly onReasonChange: (value: string) => void;
  readonly onExecute: () => void;
}

export function ControlledCutoverFields({
  manifestHash, requirements, isCuttingOver, reason, reasonError, onReasonChange, onExecute
}: ControlledCutoverFieldsProps) {
  const unlocked = requirements.every((requirement) => requirement.met);
  const disabled = !unlocked || isCuttingOver;
  return (
    <>
      <RehearsalStep step={3} title="Review the result"
        description="Live cutover stays locked until every line below is met."
        status={unlocked ? { label: 'Ready', tone: 'success' } : { label: 'Not met', tone: 'neutral' }}>
        <ul className="eq-requirements">
          {requirements.map(({ label, met }) => (
            <li key={label} data-met={met}>
              <span className="eq-requirement-mark"><Icon name={met ? 'check' : 'lock'} size={13} /></span>
              {label}
              <span className="sr-only">{met ? ': met' : ': not met'}</span>
            </li>
          ))}
        </ul>
      </RehearsalStep>
      <RehearsalStep id="cutover" step={4} title="Live cutover"
        description="Writes the rehearsed rows to production. Get the signed client approval first."
        status={unlocked ? { label: 'Unlocked', tone: 'warning' } : { label: 'Locked', tone: 'neutral' }}>
        <p className="mb-4 wrap-anywhere">
          Locked manifest hash: <code>{manifestHash ?? 'Run a rehearsal first'}</code>
        </p>
        <AccessibleField
          id="mig-cutover-reason"
          label="Live Cutover Audit Reason"
          hint="At least 10 characters. Saved permanently with the run."
          error={reasonError}
          required
        >
          {(aria) => (
            <Input {...aria} maxLength={500} disabled={disabled} value={reason}
              onChange={(event) => onReasonChange(event.target.value)} />
          )}
        </AccessibleField>
        <Button type="button" variant="danger" disabled={disabled} onClick={onExecute}>
          {isCuttingOver ? 'Executing Live Cutover...' : '4. Execute Controlled Live Cutover'}
        </Button>
      </RehearsalStep>
    </>
  );
}
