import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RecordPaymentModal } from '@/features/billing/payments/components/record-payment-modal';
import { PurchaseRequestCard } from '@/features/billing/purchase-requests/components/purchase-request-card';
import { suggestNextDueDate } from '@/features/billing/subscriptions/billing-cycle';

const id = '11111111-1111-4111-8111-111111111111';
const plan = {
  id, serviceId: id, serviceName: 'Zoho Bigin', planName: 'Premier', businessId: 'SUB-00001',
  expectedAmount: 300, currencyCode: 'PHP', cycle: 'Monthly', subscriptionStatus: 'Active',
  verificationStatus: 'Verified', verifiedNextDueDate: '2027-01-31', calculatedDueStatus: 'Current', rowVersion: 4
};
const json = (data: unknown, status = 200) =>
  new Response(JSON.stringify(data), { status, headers: { 'Content-Type': 'application/json' } });
const paid = { id: 'p1', businessId: 'PAY-00009', amount: 300, currencyCode: 'PHP', paidOnDate: '2027-01-30', entryStatus: 'Recorded' };

function fillPayment() {
  for (const [label, value] of [
    [/^Amount/, '300'], [/Period Start/, '2027-01-31'], [/Period End/, '2027-02-27'],
    [/Paid On Date/, '2027-01-30'], [/Payment Method/, 'Card']
  ] as const) fireEvent.change(screen.getByLabelText(label), { target: { value } });
}
function confirmPayment() {
  fireEvent.click(screen.getByRole('button', { name: 'Review payment' }));
  fireEvent.click(screen.getByRole('button', { name: 'Confirm payment' }));
}

describe('Next due date and purchase request details', () => {
  afterEach(() => vi.restoreAllMocks());

  it('suggests one cycle later and keeps to the last day of short months', () => {
    expect(suggestNextDueDate('2027-01-31', 'Monthly')).toBe('2027-02-28');
    expect(suggestNextDueDate('2026-12-04', 'Monthly')).toBe('2027-01-04');
    expect(suggestNextDueDate('2026-11-30', 'Quarterly')).toBe('2027-02-28');
    expect(suggestNextDueDate('2028-02-29', 'Annual')).toBe('2029-02-28');
    expect(suggestNextDueDate('2026-12-04', 'OneTime')).toBeNull();
    expect(suggestNextDueDate(null, 'Monthly')).toBeNull();
  });

  it('saves the new amount and due date only after the payment, using the latest version', async () => {
    const fetch = vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(json(paid))
      .mockResolvedValueOnce(json({ ...plan, expectedAmount: 320, rowVersion: 5 }))
      .mockResolvedValueOnce(json({ subscriptionId: id, verifiedNextDueDate: '2027-02-28', verificationStatus: 'Verified', calculatedDueStatus: 'Current', rowVersion: 6 }));
    const changed = vi.fn();
    const close = vi.fn();
    render(<RecordPaymentModal subscription={plan} entries={[]} canSetNextDue onSubscriptionChanged={changed} onRecorded={vi.fn()} onClose={close} />);
    fillPayment();
    fireEvent.click(screen.getByRole('checkbox', { name: /next due date to 2027-02-28/ }));
    fireEvent.change(screen.getByLabelText(/Next expected charge/), { target: { value: '320' } });
    confirmPayment();
    await waitFor(() => expect(close).toHaveBeenCalled());
    expect(fetch.mock.calls.map(([url]) => String(url).split('/').pop())).toEqual(['payments', id, 'verify-due']);
    expect(JSON.parse(String(fetch.mock.calls[2][1]?.body))).toMatchObject({ verifiedNextDueDate: '2027-02-28', expectedRowVersion: 5 });
    expect(changed).toHaveBeenCalledWith(expect.objectContaining({ expectedAmount: 320, rowVersion: 6 }));
  });

  it('never offers to record the payment again when only the due date fails', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValueOnce(json(paid)).mockResolvedValueOnce(json({ detail: 'Changed.' }, 409));
    const recorded = vi.fn();
    render(<RecordPaymentModal subscription={plan} entries={[]} canSetNextDue onRecorded={recorded} onClose={vi.fn()} />);
    fillPayment();
    fireEvent.click(screen.getByRole('checkbox'));
    confirmPayment();
    expect(await screen.findByText(/do not record it again/)).toBeInTheDocument();
    expect(recorded).toHaveBeenCalledTimes(1);
    expect(screen.queryByRole('button', { name: /payment/ })).toBeNull();
  });

  it('refuses a next due date that is not later, and hides the option without permission', () => {
    const fetch = vi.spyOn(globalThis, 'fetch');
    const view = render(<RecordPaymentModal subscription={plan} entries={[]} canSetNextDue onRecorded={vi.fn()} onClose={vi.fn()} />);
    fillPayment();
    fireEvent.click(screen.getByRole('checkbox'));
    fireEvent.change(screen.getByLabelText(/^Next due date/), { target: { value: '2027-01-31' } });
    fireEvent.click(screen.getByRole('button', { name: 'Review payment' }));
    expect(screen.getByRole('alert')).toHaveTextContent('must be after the current one');
    expect(fetch).not.toHaveBeenCalled();
    view.unmount();
    render(<RecordPaymentModal subscription={plan} entries={[]} onRecorded={vi.fn()} onClose={vi.fn()} />);
    expect(screen.queryByRole('checkbox')).toBeNull();
  });

  it('shows what is missing, saves details, then offers the PDF', async () => {
    const details = {
      subscriptionId: id, categoryName: null, supplierName: null, supplierAddress: null, vatStatus: 'NotSet',
      suggestedSupplierName: 'Zoho', reminderDays: null, requestDays: null, createAutomatically: false, isSendingEnabled: false,
      missingItems: ['Enter the supplier name.'], canPreview: false, rowVersion: 0
    };
    const fetch = vi.spyOn(globalThis, 'fetch').mockResolvedValue(json({
      ...details, supplierName: 'Zoho', vatStatus: 'NonVat', missingItems: [], canPreview: true, rowVersion: 1
    }));
    render(<PurchaseRequestCard subscriptionId={id} subscriptionVersion={1} initialDetails={details} canEdit canPreview />);
    expect(screen.getByText('Enter the supplier name.')).toBeInTheDocument();
    expect(screen.queryByRole('link')).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: 'Edit details' }));
    expect(screen.getByLabelText('Supplier name')).toHaveValue('Zoho');
    fireEvent.change(screen.getByLabelText('VAT or non-VAT'), { target: { value: '2' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save details' }));
    expect(await screen.findByText('Ready')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Open renewal PDF' })).toHaveAttribute('href', expect.stringContaining('/purchase-request/renewal-summary'));
    expect(JSON.parse(String(fetch.mock.calls[0][1]?.body))).toMatchObject({ supplierName: 'Zoho', vatStatus: 2, expectedRowVersion: 0 });
  });
});
