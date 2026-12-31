'use client';

import { useRef, useState } from 'react';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { formatCurrency } from '@/lib/utils/currency';
import { requestState } from '../../payments/payment-due';
import { listPurchaseRequests, retryPurchaseRequest, type PurchaseRequestDto } from '../api/purchase-requests.client';

export function PurchaseRequestHistory({ subscriptionId, initialRequests, canRetry }: {
  readonly subscriptionId: string;
  readonly initialRequests: ReadonlyArray<PurchaseRequestDto>;
  readonly canRetry: boolean;
}) {
  const [requests, setRequests] = useState(initialRequests);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<TranslatedUiError | null>(null);
  const running = useRef(false);

  const run = async (work?: () => Promise<unknown>) => {
    // A ref, because two quick clicks both arrive before the button is redrawn as disabled.
    if (running.current) return;
    running.current = true;
    setBusy(true);
    setError(null);
    try {
      await work?.();
      setRequests(await listPurchaseRequests(subscriptionId));
    } catch (err) {
      setError(err instanceof ApiClientError
        ? err.translated
        : translateProblemDetails({ detail: 'The purchase requests could not be updated.' }, 500));
    } finally {
      running.current = false;
      setBusy(false);
    }
  };

  return (
    <div className="mt-6">
      <div className="mb-3 flex flex-wrap items-center justify-between gap-3">
        <h3 id="purchase-request-history">Purchase requests</h3>
        <Button disabled={busy} onClick={() => run()}>Refresh status</Button>
      </div>
      <UnderstandableErrorSummary error={error} />
      <DataTable
        caption="Purchase requests for this subscription"
        rows={requests}
        getRowKey={(row) => row.id}
        emptyMessage="No purchase requests yet."
        columns={[
          { key: 'id', header: 'Request ID', isRowHeader: true, render: (row) => <code>{row.businessId}</code> },
          { key: 'due', header: 'Bill due', render: (row) => row.dueDate },
          { key: 'amount', header: 'Amount', render: (row) => formatCurrency(Number(row.amount), row.currencyCode) },
          { key: 'zoho', header: 'Zoho number', render: (row) => row.zohoRequestNumber ?? 'None yet' },
          { key: 'status', header: 'Status', render: (row) => {
            const state = requestState(row.status);
            return <><Badge tone={state.tone}>{state.label}</Badge>
              {row.statusReason && <small className="block text-text-muted wrap-anywhere">{row.statusReason}</small>}</>;
          } },
          { key: 'action', header: 'Action', render: (row) => canRetry && row.canRetry
            ? <Button disabled={busy} aria-label={`Retry ${row.businessId}`}
                onClick={() => run(() => retryPurchaseRequest(row.id, Number(row.rowVersion)))}>Retry</Button>
            : <span className="text-text-muted">None</span> }
        ]}
      />
    </div>
  );
}
