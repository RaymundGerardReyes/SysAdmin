import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ServiceDetailHeader } from '@/features/access/services/components/service-detail-header';
import { SubscriptionDetailPanel } from '@/features/billing/subscriptions/components/subscription-detail-panel';
import { DepartmentDetailActions } from '@/features/core/departments/components/department-detail-actions';

describe('Wave A (v1.4.0) Detail Hydration & Edit Modals integration', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('updates a service via PUT /api/v1/access/services/{id} with expectedRowVersion and Idempotency-Key', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify({ id: 'svc-1', name: 'Slack Enterprise', status: 'Paused', rowVersion: 2 }), {
        status: 200,
        headers: { 'Content-Type': 'application/json' }
      })
    );

    render(
      <ServiceDetailHeader
        initialService={{
          id: 'svc-1',
          businessId: 'SVC-101',
          name: 'Slack',
          category: 'Collaboration',
          providerVendor: 'Salesforce',
          portalUrl: 'https://slack.com/admin',
          status: 'Active',
          notes: null,
          rowVersion: 1
        }}
      />
    );

    fireEvent.click(screen.getByRole('button', { name: /edit service/i }));
    fireEvent.change(screen.getByLabelText(/service name/i), { target: { value: 'Slack Enterprise' } });
    fireEvent.change(screen.getByLabelText(/service status/i), { target: { value: '2' } });
    fireEvent.click(screen.getByRole('button', { name: /save service/i }));

    await waitFor(() => expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Slack Enterprise (SVC-101)'));
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('/api/v1/access/services/svc-1');
    expect(init.method).toBe('PUT');
    expect(new Headers(init.headers).get('Idempotency-Key')).toMatch(/^svc-update-/);
    expect(JSON.parse(String(init.body))).toMatchObject({ name: 'Slack Enterprise', status: 2, expectedRowVersion: 1 });
  });

  it('warns when BillingCycle changes and updates subscription via PUT /api/v1/billing/subscriptions/{id}', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify({
          id: 'sub-1',
          planName: 'Enterprise Annual',
          cycle: 'Annual',
          expectedAmount: 1200,
          currencyCode: 'USD',
          verificationStatus: 'Unverified',
          rowVersion: 4
        }),
        { status: 200, headers: { 'Content-Type': 'application/json' } }
      )
    );

    render(
      <SubscriptionDetailPanel
        initialSubscription={{
          id: 'sub-1',
          businessId: 'SUB-201',
          serviceId: 'svc-1',
          serviceName: 'GitHub',
          planName: 'Team Monthly',
          cycle: 'Monthly',
          expectedAmount: 120,
          currencyCode: 'USD',
          subscriptionStatus: 'Active',
          verificationStatus: 'Verified',
          verifiedNextDueDate: '2026-12-31',
          calculatedDueStatus: 'Current',
          rowVersion: 3
        }}
      />
    );

    fireEvent.click(screen.getByRole('button', { name: /edit plan/i }));
    fireEvent.change(screen.getByLabelText(/billing cycle/i), { target: { value: '3' } });
    expect(screen.getByText(/Billing Cycle Change Resets Verification/i)).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText(/plan name/i), { target: { value: 'Enterprise Annual' } });
    fireEvent.change(screen.getByLabelText(/expected amount/i), { target: { value: '1200' } });
    fireEvent.click(screen.getByRole('button', { name: /save plan/i }));

    await waitFor(() => expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('GitHub — Enterprise Annual'));
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('/api/v1/billing/subscriptions/sub-1');
    expect(init.method).toBe('PUT');
    expect(JSON.parse(String(init.body))).toMatchObject({ cycle: 3, expectedAmount: 1200, expectedRowVersion: 3 });
  });

  it('clears department head inline on /core/departments/[departmentId]', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(JSON.stringify({ departmentId: 'dept-1', rowVersion: 3 }), {
        status: 200,
        headers: { 'Content-Type': 'application/json' }
      })
    );

    render(
      <DepartmentDetailActions
        initialDepartment={{
          id: 'dept-1',
          businessId: 'DEPT-ENG',
          name: 'Engineering',
          description: 'Core R&D',
          status: 'Active',
          parentDepartmentId: null,
          headEmployeeId: 'emp-1',
          headEmployeeName: 'Ada Lovelace',
          rowVersion: 2
        }}
      />
    );

    fireEvent.click(screen.getByRole('button', { name: /clear head/i }));
    await waitFor(() => expect(screen.getByText('Unassigned')).toBeInTheDocument());
    expect(String(fetchMock.mock.calls[0]?.[0])).toContain('/api/v1/core/departments/dept-1/head?expectedRowVersion=2');
  });
});
