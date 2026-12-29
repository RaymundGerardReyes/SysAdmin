import { AccessibleField } from '@/components/forms/accessible-field';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { CONTRACT_OPTIONS, expectedTab } from '../../contracts/contract-catalog';
import type { RehearsalInputs } from '../cutover-policy';

interface InputGroupProps {
  readonly inputs: RehearsalInputs;
  readonly onChange: (patch: Partial<RehearsalInputs>) => void;
}

export function SourceFields({ inputs, onChange }: InputGroupProps) {
  return (
    <div className="eq-field-grid">
      <AccessibleField id="mig-wb" label="Workbook ID" required>
        {(p) => <Input {...p} name="workbookId" disableAutocorrect value={inputs.workbookId}
          onChange={(e) => onChange({ workbookId: e.target.value })} />}
      </AccessibleField>
      <AccessibleField id="mig-ck" label="Contract Key" required>
        {(p) => <Select {...p} name="contractKey" value={inputs.contractKey} options={CONTRACT_OPTIONS}
          onChange={(e) => onChange({ contractKey: e.target.value })} />}
      </AccessibleField>
      <AccessibleField id="mig-mh" label="Manifest Hash" required>
        {(p) => <Input {...p} name="manifestHash" disableAutocorrect placeholder="sha256-..." value={inputs.manifestHash}
          onChange={(e) => onChange({ manifestHash: e.target.value })} />}
      </AccessibleField>
    </div>
  );
}

export function GateFields({ contractKey, tab, headers, onTabChange, onHeadersChange }: {
  readonly contractKey: string;
  readonly tab: string;
  readonly headers: string;
  readonly onTabChange: (value: string) => void;
  readonly onHeadersChange: (value: string) => void;
}) {
  return (
    <div className="eq-field-grid">
      <AccessibleField id="mig-tab" label="Safety Gate Sheet Tab" hint={`This contract reads the ${expectedTab(contractKey)} tab.`}>
        {(p) => <Input {...p} disableAutocorrect value={tab} onChange={(e) => onTabChange(e.target.value)} />}
      </AccessibleField>
      <AccessibleField id="mig-headers" label="Safety Gate Observed Headers (comma-separated)" hint="Copy row 1 in its original order.">
        {(p) => <Input {...p} disableAutocorrect value={headers} onChange={(e) => onHeadersChange(e.target.value)} />}
      </AccessibleField>
    </div>
  );
}

const COUNTS = [
  { id: 'mig-src', key: 'sourceRowCount', label: 'Source Row Count' },
  { id: 'mig-stg', key: 'stagedValidCount', label: 'Staged Valid Count' },
  { id: 'mig-quarantined', key: 'quarantinedCount', label: 'Quarantined Row Count' },
  { id: 'mig-empty', key: 'emptyCount', label: 'Skipped Empty Row Count' }
] as const;

export function CountFields({ inputs, onChange }: InputGroupProps) {
  return (
    <div className="eq-field-grid">
      {COUNTS.map(({ id, key, label }) => (
        <AccessibleField key={id} id={id} label={label} required>
          {(p) => <Input {...p} name={key} type="number" inputMode="numeric" min={0} step={1} value={inputs[key]}
            onChange={(e) => onChange({ [key]: e.target.value })} />}
        </AccessibleField>
      ))}
    </div>
  );
}
