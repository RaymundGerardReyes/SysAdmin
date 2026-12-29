import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { SubscriptionDueMonitor } from '@/features/billing/subscriptions/components/subscription-due-monitor';
import { PaymentLedgerTable } from '@/features/billing/payments/components/payment-ledger-table';

describe('SubscriptionDueMonitor & PaymentLedgerTable integration', () => {
  it('transitions subscription from Unverified to Verified and appends compensating void without deleting original payment', async () => {
    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce({
        ok: true,
        status: 200,
        json: async () => ({
          subscriptionId: '11111111-1111-4111-8111-111111111111',
          verifiedNextDueDate: '2026-12-15',
          verificationStatus: 'Verified',
          calculatedDueStatus: 'Upcoming',
          rowVersion: 2
        })
      })
      .mockResolvedValueOnce({
        ok: true,
        status: 200,
        json: async () => ({
          voidEntryId: 'pay-void-1',
          voidBusinessId: 'PAY-VOID01',
          originalPaymentId: 'pay-orig-1',
          offsettingAmount: -2500,
          currencyCode: 'PHP',
          entryStatus: 'CompensatingVoid'
        })
      });
    vi.stubGlobal('fetch', fetchMock);

    render(
      <div>
        <SubscriptionDueMonitor
          initialSubscriptions={[
            {
              id: '11111111-1111-4111-8111-111111111111',
              businessId: 'SUB-FIGMA01',
              serviceId: 'svc-1',
              serviceName: 'Figma',
              planName: 'Organization',
              cycle: 'Monthly',
              expectedAmount: 2500,
              currencyCode: 'PHP',
              subscriptionStatus: 'Active',
              verificationStatus: 'Unverified',
              verifiedNextDueDate: null,
              calculatedDueStatus: 'Unverified',
              rowVersion: 1
            }
          ]}
        />
        <PaymentLedgerTable
          subscriptionId="11111111-1111-4111-8111-111111111111"
          initialEntries={[
            {
              id: 'pay-orig-1',
              businessId: 'PAY-1001',
              subscriptionId: '11111111-1111-4111-8111-111111111111',
              subscriptionBusinessId: 'SUB-FIGMA01',
              amount: 2500,
              currencyCode: 'PHP',
              periodStartDate: '2026-11-01',
              periodEndDate: '2026-11-30',
              paidOnDate: '2026-11-02',
              paymentMethod: 'Corporate Card',
              referenceNumber: 'INV-01',
              entryStatus: 'Recorded',
              voidedPaymentId: null,
              voidReason: null,
              recordedAtUtc: '2026-11-02T00:00:00Z',
              recordedByActorId: 'usr-fin-1'
            }
          ]}
        />
      </div>
    );

    expect(screen.getByText('Unverified Due Date')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: /Verify due date for SUB-FIGMA01/i }));
    fireEvent.change(screen.getByLabelText(/Verified Next Due Date/i), { target: { value: '2026-12-15' } });
    fireEvent.click(screen.getByRole('button', { name: /Confirm Verified Due Date/i }));

    await waitFor(() => {
      expect(screen.getByText(/Upcoming.*\(2026-12-15\)/i)).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Post compensating void for PAY-1001/i }));
    fireEvent.change(screen.getByLabelText(/Audit Reason/i), {
      target: { value: 'Duplicate card settlement reversal.' }
    });
    fireEvent.click(screen.getByRole('button', { name: /Append Compensating Void/i }));

    await waitFor(() => {
      expect(screen.getByText('PAY-VOID01')).toBeInTheDocument();
      expect(screen.getByText('PAY-1001')).toBeInTheDocument();
    });
    vi.unstubAllGlobals();
  });
});
