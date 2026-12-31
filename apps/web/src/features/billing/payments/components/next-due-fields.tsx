import { AccessibleField } from '@/components/forms/accessible-field';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import type { NextDueDraft } from '../next-due';

export interface NextDueFieldsProps {
  readonly currencyCode: string;
  readonly value: NextDueDraft;
  readonly onChange: (value: NextDueDraft) => void;
}

export function NextDueFields({ currencyCode, value, onChange }: NextDueFieldsProps) {
  return (
    <fieldset className="my-3 rounded-lg border border-border-subtle p-4">
      <label className="flex items-center gap-2 font-semibold">
        <input type="checkbox" checked={value.confirmed} onChange={(e) => onChange({ ...value, confirmed: e.target.checked })} />
        Also set the next due date to {value.date || 'a new date'}
      </label>
      <p className="mt-1 text-text-muted">Tick this after checking the supplier&apos;s bill or website.</p>
      {value.confirmed && <div className="mt-3 grid gap-x-3 sm:grid-cols-2">
        <AccessibleField id="next-due-date" label="Next due date" required>
          {(p) => <Input {...p} type="date" value={value.date} onChange={(e) => onChange({ ...value, date: e.target.value })} />}
        </AccessibleField>
        <AccessibleField id="next-due-charge" label={`Next expected charge (${currencyCode})`} required>
          {(p) => <Input {...p} type="number" min="0.01" step="0.01" inputMode="decimal" value={value.amount}
            onChange={(e) => onChange({ ...value, amount: e.target.value })} />}
        </AccessibleField>
      </div>}
    </fieldset>
  );
}

export function NextDueSaveFailed({ reason, onClose }: { readonly reason: string; readonly onClose: () => void }) {
  return (
    <ModalDialog open title="Payment recorded" onClose={onClose}>
      <AlertBanner tone="warning" title="The next due date was not saved">
        {reason} Your payment is saved, so do not record it again. Set the next due date from the Subscriptions page.
      </AlertBanner>
      <div className="mt-4 flex justify-end"><Button variant="primary" onClick={onClose}>Close</Button></div>
    </ModalDialog>
  );
}
