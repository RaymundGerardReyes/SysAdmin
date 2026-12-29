import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RecordPaymentModal } from '@/features/billing/payments/components/record-payment-modal';
import { SubscriptionDueMonitor } from '@/features/billing/subscriptions/components/subscription-due-monitor';
import { monthlyReserve } from '@/features/billing/subscriptions/monthly-reserve';
import { UserSessionsAndRolesDrawer } from '@/features/identity/users/components/user-sessions-and-roles-drawer';
import { ReadinessGuide } from '@/features/migration/readiness-guide';

const id = '11111111-1111-4111-8111-111111111111';
const plan = {
  id, serviceId: id, serviceName: 'Workspace', planName: 'Business', businessId: 'SUB-00001',
  expectedAmount: 300, currencyCode: 'PHP', cycle: 'Monthly', subscriptionStatus: 'Active',
  verificationStatus: 'Verified', verifiedNextDueDate: '2026-12-10', calculatedDueStatus: 'Overdue', rowVersion: 1
};
const annual = { ...plan, id: '2', businessId: 'SUB-00002', serviceName: 'Design', cycle: 'Annual', expectedAmount: 600 };
const json = (data: unknown) => new Response(JSON.stringify(data), { headers: { 'Content-Type': 'application/json' } });

describe('Workspace reviews', () => {
  afterEach(() => vi.restoreAllMocks());

  it('calculates recurring costs separately for each currency and excludes cancelled or one-time charges', () => {
    const total = monthlyReserve([plan, annual, { ...plan, cycle: 'Quarterly' },
      { ...plan, cycle: 'OneTime' }, { ...annual, subscriptionStatus: 'Cancelled' }, { ...annual, currencyCode: 'USD' }]);
    expect(total).toContain('₱450.00');
    expect(total).toMatch(/ · .*50\.00$/);
  });

  it('updates status counts with the cycle and search, then restores all results', () => {
    render(<SubscriptionDueMonitor initialSubscriptions={[plan, annual]} />);
    fireEvent.change(screen.getByLabelText(/Billing cycle/i), { target: { value: 'Annual' } });
    expect(screen.getByText('Overdue · 1')).toBeInTheDocument();
    expect(screen.getByText('₱50.00')).toBeInTheDocument();
    fireEvent.change(screen.getByRole('searchbox'), { target: { value: 'missing' } });
    expect(screen.getByText(/No records match/i)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Clear filters' }));
    expect(screen.getByText('Overdue · 2')).toBeInTheDocument();
  });

  it('includes earlier period payments in the preview and only writes after explicit confirmation', async () => {
    const entry = {
      id: '1', subscriptionId: id, businessId: 'PAY-00001', subscriptionBusinessId: plan.businessId,
      periodStartDate: '2026-11-01', periodEndDate: '2026-11-30', paidOnDate: '2026-11-10', paymentMethod: 'Card',
      referenceNumber: null, amount: 100, currencyCode: 'PHP', entryStatus: 'Recorded', voidedPaymentId: null,
      voidReason: null, recordedAtUtc: '2026-11-10', recordedByActorId: id
    };
    const fetch = vi.spyOn(globalThis, 'fetch').mockResolvedValue(json({ ...entry, id: '2', businessId: 'PAY-00002' }));
    const recorded = vi.fn();
    render(<RecordPaymentModal subscription={plan} entries={[entry, { ...entry, periodStartDate: '2026-10-01' }]}
      onRecorded={recorded} onClose={vi.fn()} />);
    expect(screen.getByLabelText(/Amount/)).toHaveValue(null);
    for (const [label, value] of [
      ['Amount', '100'], ['Period Start', entry.periodStartDate], ['Period End', entry.periodEndDate],
      ['Paid On Date', entry.paidOnDate], ['Payment Method', 'Card']
    ]) fireEvent.change(screen.getByLabelText(new RegExp(label)), { target: { value } });
    fireEvent.click(screen.getByRole('button', { name: 'Review payment' }));
    expect(screen.getByText(/Remaining after payment.*100.00/)).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Edit payment' }));
    expect(screen.getByLabelText(/Amount/)).toHaveValue(100);
    fireEvent.click(screen.getByRole('button', { name: 'Review payment' }));
    expect(fetch).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole('button', { name: 'Confirm payment' }));
    await waitFor(() => expect(recorded).toHaveBeenCalledTimes(1));
    expect(JSON.parse(String(fetch.mock.calls[0][1]?.body))).toMatchObject({ amount: 100, businessId: null });
  });

  it('recognizes assigned roles regardless of case and resets acknowledgment when the selection changes', async () => {
    const roles = ['ADMIN', 'FINANCE', 'HR'].map((code) => ({ id: code, code, name: code }));
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (url) => {
      if (String(url).endsWith('/roles')) return json(roles);
      if (String(url).includes('/sessions')) return json([]);
      return json({ id, displayName: 'Alex', email: 'alex@example.test', roles: ['admin'] });
    });
    render(<UserSessionsAndRolesDrawer userId={id} />);
    const select = await screen.findByLabelText('Add a role');
    expect(select).toHaveValue('');
    expect(screen.queryByRole('option', { name: /ADMIN/ })).toBeNull();
    fireEvent.change(select, { target: { value: 'FINANCE' } });
    const assign = screen.getByRole('button', { name: 'Add role' });
    expect(assign).toBeDisabled();
    fireEvent.click(screen.getByRole('checkbox'));
    expect(assign).toBeEnabled();
    fireEvent.change(select, { target: { value: 'HR' } });
    expect(assign).toBeDisabled();
  });

  it('finds readiness examples inside collapsed sections and clears the search', () => {
    render(<ReadinessGuide />);
    expect(screen.getByText('19 of 19 sections')).toBeInTheDocument();
    fireEvent.change(screen.getByRole('searchbox'), { target: { value: 'ex-001' } });
    expect(screen.getByText('Quarantine detail · EX-001').closest('details')).toHaveAttribute('open');
    fireEvent.click(screen.getByRole('button', { name: 'Clear filters' }));
    expect(screen.getByText('19 of 19 sections')).toBeInTheDocument();
  });
});
