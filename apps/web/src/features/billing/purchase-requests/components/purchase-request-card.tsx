'use client';

import { useEffect, useRef, useState } from 'react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { getPurchaseRequestDetails, renewalSummaryUrl, type PurchaseRequestDetailsDto, type PurchaseRequestDto } from '../api/purchase-requests.client';
import { EditPurchaseRequestModal } from './edit-purchase-request-modal';
import { PurchaseRequestHistory } from './purchase-request-history';

export const VAT_LABELS: Record<string, string> = { NotSet: 'Not set', Vat: 'VAT', NonVat: 'Non-VAT' };

const daysText = (value: unknown, blank: string) =>
  value === null || value === undefined ? blank
    : Number(value) === 0 ? 'On the due date' : `${value} ${Number(value) === 1 ? 'day' : 'days'} before the due date`;

export interface PurchaseRequestCardProps {
  readonly subscriptionId: string;
  readonly subscriptionVersion: number;
  readonly initialDetails: PurchaseRequestDetailsDto;
  readonly canEdit: boolean;
  readonly canPreview: boolean;
  readonly canRetry?: boolean;
  readonly initialRequests?: ReadonlyArray<PurchaseRequestDto> | null;
}

export function PurchaseRequestCard({ subscriptionId, subscriptionVersion, initialDetails, canEdit, canPreview, canRetry = false, initialRequests }: PurchaseRequestCardProps) {
  const [details, setDetails] = useState(initialDetails);
  const [editing, setEditing] = useState(false);
  const loadedVersion = useRef(subscriptionVersion);
  const editArea = useRef<HTMLSpanElement>(null);

  // The form is removed from the page when it closes, so the browser cannot return the focus by itself.
  const closeForm = () => {
    setEditing(false);
    requestAnimationFrame(() => editArea.current?.querySelector('button')?.focus());
  };

  // Editing the plan above changes what is still missing here.
  useEffect(() => {
    if (loadedVersion.current === subscriptionVersion) return;
    loadedVersion.current = subscriptionVersion;
    let current = true;
    getPurchaseRequestDetails(subscriptionId).then((next) => { if (current) setDetails(next); }, () => undefined);
    return () => { current = false; };
  }, [subscriptionId, subscriptionVersion]);

  const rows = [
    ['Zoho category', details.categoryName],
    ['Supplier name', details.supplierName],
    ['Supplier address', details.supplierAddress],
    ['VAT or non-VAT', VAT_LABELS[details.vatStatus] ?? details.vatStatus],
    ['Remind me', daysText(details.reminderDays, 'Follows the notification rule')],
    ['Create the Zoho request', daysText(details.requestDays, 'Same day as the reminder')],
    ['Automatic requests', details.createAutomatically ? 'On' : 'Off']
  ];

  return (
    <section className="eq-panel my-5" aria-labelledby="purchase-request-heading">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h2 id="purchase-request-heading">Purchase request details</h2>
          <p className="text-text-muted">Used for payment reminders, the renewal PDF and Zoho.{details.isSendingEnabled ? '' : ' Nothing is sent to Zoho yet.'}</p>
        </div>
        <div className="flex flex-wrap gap-3">
          {canPreview && details.canPreview && <a className="eq-btn" href={renewalSummaryUrl(subscriptionId)}
            target="_blank" rel="noopener noreferrer">Open renewal PDF</a>}
          {canEdit && <span ref={editArea}><Button variant="primary" onClick={() => setEditing(true)}>Edit details</Button></span>}
        </div>
      </div>
      <dl className="my-4 grid gap-4 sm:grid-cols-2">
        {rows.map(([label, value]) => <div key={label}>
          <dt className="text-text-muted">{label}</dt>
          <dd className="m-0 font-semibold">{value || 'Not set'}</dd>
        </div>)}
      </dl>
      {details.missingItems.length === 0
        ? <Badge variant="success">Ready</Badge>
        : <div>
            <p className="font-semibold">Still needed</p>
            <ul className="list-disc pl-5">{details.missingItems.map((item) => <li key={item}>{item}</li>)}</ul>
          </div>}
      {initialRequests && <PurchaseRequestHistory subscriptionId={subscriptionId} initialRequests={initialRequests} canRetry={canRetry} />}
      {editing && <EditPurchaseRequestModal subscriptionId={subscriptionId} details={details}
        onClose={closeForm} onSaved={(saved) => { setDetails(saved); closeForm(); }} />}
    </section>
  );
}
