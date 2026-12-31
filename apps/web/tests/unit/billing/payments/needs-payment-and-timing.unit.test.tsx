import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { NeedsPaymentPanel } from '@/features/billing/payments/components/needs-payment-panel';
import { dueLabel, paymentAction, requestState } from '@/features/billing/payments/payment-due';
import { EditPurchaseRequestModal } from '@/features/billing/purchase-requests/components/edit-purchase-request-modal';

const id = '11111111-1111-4111-8111-111111111111';
const details = {
  subscriptionId: id, categoryName: 'SP-001', supplierName: 'Zoho', supplierAddress: null, vatStatus: 'NotSet',
  suggestedSupplierName: null, reminderDays: 14, requestDays: null, createAutomatically: false, isSendingEnabled: false,
  missingItems: [], canPreview: true, rowVersion: 2
};
const reminderField = () => screen.getByLabelText('Remind me this many days before');
const save = () => fireEvent.click(screen.getByRole('button', { name: 'Save details' }));

describe('Needs payment and timing', () => {
  afterEach(() => vi.restoreAllMocks());

  it('U25 words the days correctly', () => {
    expect([2, 1, 0, -1, -3].map(dueLabel)).toEqual(['Due in 2 days', 'Due in 1 day', 'Due today', '1 day late', '3 days late']);
  });

  it('U26 gives each situation its one action', () => {
    const page = `/billing/subscriptions/${id}`;
    const actionFor = (nextAction: string) => paymentAction({ subscriptionId: id, nextAction });
    expect(actionFor('RecordPayment')).toEqual({ label: 'Record payment', href: `${page}/payments` });
    expect(actionFor('SetNextDueDate')).toEqual({ label: 'Set next due date', href: page });
    expect(actionFor('CompleteDetails')).toEqual({ label: 'Complete details', href: `${page}#purchase-request-heading` });
    expect(actionFor('ReviewRequest')).toEqual({ label: 'Review failed request', href: `${page}#purchase-request-history` });
  });

  it('U27 gives every request state a plain label and colour', () => {
    const states = ['Planned', 'Sending', 'Checking', 'Created', 'Submitted', 'Held', 'Failed', 'Cancelled'].map(requestState);
    expect(new Set(states.map((state) => state.label)).size).toBe(8);
    expect(requestState('Submitted').tone).toBe('success');
    expect(requestState('Failed').tone).toBe('danger');
    expect(requestState('Held')).toEqual({ label: 'Needs your review', tone: 'warning' });
  });

  it('U28 refuses decimals, text and signs for days', () => {
    const fetch = vi.spyOn(globalThis, 'fetch');
    render(<EditPurchaseRequestModal subscriptionId={id} details={details} onClose={vi.fn()} onSaved={vi.fn()} />);
    for (const value of ['7.5', 'seven', '-1', '1e1', '91']) {
      fireEvent.change(reminderField(), { target: { value } });
      save();
      expect(screen.getByRole('alert')).toHaveTextContent('whole number from 0 to 90');
    }
    expect(fetch).not.toHaveBeenCalled();
  });

  it('U29 saves a cleared days field as blank and a typed zero as zero', async () => {
    const fetch = vi.spyOn(globalThis, 'fetch').mockResolvedValue(new Response(JSON.stringify(details), { status: 200 }));
    const saved = vi.fn();
    render(<EditPurchaseRequestModal subscriptionId={id} details={details} onClose={vi.fn()} onSaved={saved} />);
    fireEvent.change(reminderField(), { target: { value: ' ' } });
    fireEvent.change(screen.getByLabelText('Create the Zoho request this many days before'), { target: { value: '0' } });
    save();
    await waitFor(() => expect(saved).toHaveBeenCalled());
    expect(JSON.parse(String(fetch.mock.calls[0][1]?.body))).toMatchObject({ reminderDays: null, requestDays: 0 });
  });

  it('U30 shows long names and large amounts in full', () => {
    const serviceName = 'International Learning Platform and Collaboration Suite for Schools '.repeat(2).trim();
    render(<NeedsPaymentPanel error={null} data={{
      asOfDate: '2027-03-01', totals: [{ currencyCode: 'PHP', amount: 1234567890.12 }],
      items: [{
        subscriptionId: id, businessId: 'SUB-00001', serviceName, planName: 'Premier', amount: 1234567890.12, currencyCode: 'PHP',
        dueDate: '2027-03-02', daysUntilDue: 1, isPaid: false, nextAction: 'RecordPayment', requestStatus: null, requestReason: null
      }]
    }} />);
    const row = screen.getByRole('row', { name: /SUB-00001/ });
    expect(within(row).getByText(serviceName)).toBeInTheDocument();
    expect(within(row).getByText('₱1,234,567,890.12')).toBeInTheDocument();
  });
});
