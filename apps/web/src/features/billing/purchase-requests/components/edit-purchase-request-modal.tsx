'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { parsePaymentDays } from '../payment-days';
import { savePurchaseRequestDetails, type PurchaseRequestDetailsDto, type VatStatus } from '../api/purchase-requests.client';

const VAT_CODES: Record<string, string> = { NotSet: '0', Vat: '1', NonVat: '2' };

const daysInput = (value: unknown) => value === null || value === undefined ? '' : String(value);

export interface EditPurchaseRequestModalProps {
  readonly subscriptionId: string;
  readonly details: PurchaseRequestDetailsDto;
  readonly onClose: () => void;
  readonly onSaved: (saved: PurchaseRequestDetailsDto) => void;
}

export function EditPurchaseRequestModal({ subscriptionId, details, onClose, onSaved }: EditPurchaseRequestModalProps) {
  const [categoryName, setCategoryName] = useState(details.categoryName ?? '');
  const [supplierName, setSupplierName] = useState(details.supplierName ?? details.suggestedSupplierName ?? '');
  const [supplierAddress, setSupplierAddress] = useState(details.supplierAddress ?? '');
  const [vatCode, setVatCode] = useState(VAT_CODES[details.vatStatus] ?? '0');
  const [reminderDays, setReminderDays] = useState(daysInput(details.reminderDays));
  const [requestDays, setRequestDays] = useState(daysInput(details.requestDays));
  const [createAutomatically, setCreateAutomatically] = useState(details.createAutomatically);
  const [showDaysErrors, setShowDaysErrors] = useState(false);
  const reminder = parsePaymentDays(reminderDays);
  const request = parsePaymentDays(requestDays);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<TranslatedUiError | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (saving) return;
    setShowDaysErrors(true);
    if (reminder.error || request.error) return;
    setSaving(true);
    setError(null);
    try {
      onSaved(await savePurchaseRequestDetails(subscriptionId, {
        categoryName: categoryName.trim() || null,
        supplierName: supplierName.trim() || null,
        supplierAddress: supplierAddress.trim() || null,
        vatStatus: Number(vatCode) as VatStatus,
        reminderDays: reminder.value,
        requestDays: request.value,
        createAutomatically,
        expectedRowVersion: Number(details.rowVersion)
      }));
    } catch (err) {
      setError(err instanceof ApiClientError
        ? err.translated
        : translateProblemDetails({ detail: 'The details could not be saved.' }, 500));
      setSaving(false);
    }
  };

  return (
    <ModalDialog open title="Edit purchase request details" onClose={onClose} preventCancel={saving}>
      <UnderstandableErrorSummary error={error} />
      <form onSubmit={handleSubmit}>
        <AccessibleField id="pr-category" label="Zoho category" hint="Copy it exactly as Zoho shows it, for example SP-001 - Systems and Platform.">
          {(p) => <Input {...p} maxLength={150} value={categoryName} onChange={(e) => setCategoryName(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="pr-supplier" label="Supplier name">
          {(p) => <Input {...p} maxLength={150} value={supplierName} onChange={(e) => setSupplierName(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="pr-address" label="Supplier address">
          {(p) => <Input {...p} maxLength={300} value={supplierAddress} onChange={(e) => setSupplierAddress(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="pr-vat" label="VAT or non-VAT">
          {(p) => <Select {...p} value={vatCode} onChange={(e) => setVatCode(e.target.value)} options={[
            { value: '0', label: 'Not set' }, { value: '1', label: 'VAT' }, { value: '2', label: 'Non-VAT' }
          ]} />}
        </AccessibleField>
        <AccessibleField id="pr-reminder-days" label="Remind me this many days before" error={showDaysErrors ? reminder.error : null}
          hint="0 to 90. Leave blank to follow the rule in Notifications.">
          {(p) => <Input {...p} inputMode="numeric" value={reminderDays} onChange={(e) => setReminderDays(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="pr-request-days" label="Create the Zoho request this many days before" error={showDaysErrors ? request.error : null}
          hint="0 to 90. Leave blank to use the same day as the reminder.">
          {(p) => <Input {...p} inputMode="numeric" value={requestDays} onChange={(e) => setRequestDays(e.target.value)} />}
        </AccessibleField>
        <label className="flex min-h-11 items-center gap-3 font-semibold">
          <input type="checkbox" checked={createAutomatically} onChange={(e) => setCreateAutomatically(e.target.checked)} />
          Create requests automatically
        </label>
        <div className="mt-4 flex justify-end gap-3">
          <Button disabled={saving} onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" disabled={saving}>{saving ? 'Saving…' : 'Save details'}</Button>
        </div>
      </form>
    </ModalDialog>
  );
}
