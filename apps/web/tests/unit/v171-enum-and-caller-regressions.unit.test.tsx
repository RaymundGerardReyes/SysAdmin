import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CreateSubscriptionModal } from '@/features/billing/subscriptions/components/create-subscription-modal';
import { SubscriptionDetailPanel } from '@/features/billing/subscriptions/components/subscription-detail-panel';
import type { SubscriptionDueSummaryDto } from '@/features/billing/subscriptions/api/subscriptions.client';
import { Employee360LifecycleActions } from '@/features/core/employees/components/employee-360-lifecycle-actions';
import { QualityExceptionQueue } from '@/features/migration/quality/components/quality-exception-queue';
import { NotificationRuleEditor } from '@/features/notifications/rules/components/notification-rule-editor';
import { searchAuditEvents } from '@/features/governance/audit/api/audit.client';

const jsonOk = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });

describe('v1.7.1 enum alignment and API caller regressions', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('B5: CreateSubscriptionModal submits 1-based BillingCycle (Monthly=1) with auto-generated SUB ID', async () => {
    const svcId = '00000000-0000-4000-8000-000000000001';
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
      if (String(input).includes('/api/v1/access/services')) {
        return jsonOk({
          items: [{
            id: svcId, businessId: 'SVC-00001', name: 'Microsoft 365', category: 'SaaS',
            providerVendor: null, portalUrl: null, status: 'Active', notes: null, rowVersion: 1
          }],
          nextCursor: null,
          hasMore: false
        });
      }
      return jsonOk({
        id: 'sub-1', businessId: 'SUB-00001', serviceId: svcId,
        planName: 'Enterprise', cycle: 'Monthly', expectedAmount: 2500, currencyCode: 'PHP',
        verificationStatus: 'Unverified', rowVersion: 1
      }, 201);
    });
    render(<CreateSubscriptionModal open onClose={() => {}} onCreated={() => {}} />);
    const serviceInput = await screen.findByLabelText(/Catalog Service/i);
    fireEvent.focus(serviceInput);
    fireEvent.click(await screen.findByText(/Microsoft 365/i));
    fireEvent.change(screen.getByLabelText(/Expected Amount/i), { target: { value: '2500' } });
    fireEvent.change(screen.getByLabelText(/Plan Name/i), { target: { value: 'Enterprise' } });
    fireEvent.click(screen.getByRole('button', { name: /Register Subscription/i }));

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(2));
    const body = JSON.parse(String((fetchMock.mock.calls[1]?.[1] as RequestInit).body));
    expect(body.businessId).toBeNull();
    expect(body.serviceId).toBe(svcId);
    expect(body.cycle).toBe(1);
  });

  it('B5: Employee360LifecycleActions requires explicit selection of Terminated (5)', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonOk({ employeeId: 'emp-1', newStatus: 'Terminated', rowVersion: 2 })
    );
    render(
      <Employee360LifecycleActions employeeId="emp-1" currentStatus="Active" currentDepartmentId="dept-1" initialRowVersion={1} />
    );
    fireEvent.click(screen.getByRole('button', { name: /Trigger Status \/ Offboarding/i }));
    expect(screen.getByLabelText(/New Employment Standing/i)).toHaveValue('');
    fireEvent.change(screen.getByLabelText(/New Employment Standing/i), { target: { value: '5' } });
    fireEvent.change(screen.getByLabelText(/Mandatory Audit Reason/i), { target: { value: 'End of contract per HR notice.' } });
    fireEvent.click(screen.getByRole('button', { name: /Confirm Standing Change/i }));

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1));
    const body = JSON.parse(String((fetchMock.mock.calls[0]?.[1] as RequestInit).body));
    expect(body.newStatus).toBe(5);
  });

  it('B5: QualityExceptionQueue defaults triage disposition to Remediated (3)', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonOk({
        id: 'ex-1', migrationRunId: null, ruleCode: 'DUP', severity: 'Error', sourceSheetName: 'Employees',
        sourceRowNumber: 2, sourceBusinessKey: 'EMP-001', fieldName: 'email', description: 'Dup',
        isBlocking: true, disposition: 'Remediated', resolutionNotes: 'Fixed in source sheet.',
        resolvedAtUtc: '2026-12-05T00:00:00Z', rowVersion: 2
      })
    );
    render(
      <QualityExceptionQueue
        initialExceptions={[{
          id: 'ex-1', migrationRunId: null, ruleCode: 'DUP', severity: 'Error', sourceSheetName: 'Employees',
          sourceRowNumber: 2, sourceBusinessKey: 'EMP-001', fieldName: 'email', description: 'Dup',
          isBlocking: true, disposition: 'Open', resolutionNotes: null, resolvedAtUtc: null, rowVersion: 1
        }]}
      />
    );
    fireEvent.click(screen.getByRole('button', { name: /Triage exception DUP row 2/i }));
    fireEvent.change(screen.getByLabelText(/Resolution Notes/i), { target: { value: 'Fixed in source sheet.' } });
    fireEvent.click(screen.getByRole('button', { name: /Save Triage Decision/i }));

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1));
    const body = JSON.parse(String((fetchMock.mock.calls[0]?.[1] as RequestInit).body));
    expect(body.disposition).toBe(3);
  });

  it('B5: NotificationRuleEditor submits selectable TriggerType (1..13) and 1-based Severity', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonOk({
        id: 'rule-1', code: 'BILLING_DUE_7D', name: 'Subscription Due Within 7 Days',
        triggerType: 'MigrationRehearsalCompleted', leadDays: 7, severity: 'Warning',
        targetRoleOrScope: 'Finance', isEnabled: true, description: null, rowVersion: 1
      })
    );
    render(<NotificationRuleEditor initialRules={[]} />);
    fireEvent.change(screen.getByLabelText(/Trigger Type/i), { target: { value: '13' } });
    fireEvent.click(screen.getByRole('button', { name: /Save Notification Rule/i }));

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1));
    const body = JSON.parse(String((fetchMock.mock.calls[0]?.[1] as RequestInit).body));
    expect(body.triggerType).toBe(13);
    expect(body.severity).toBe(2);
  });

  it('B6b: searchAuditEvents sends targetEntityType and targetEntityId', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonOk({ items: [], nextCursor: null, hasMore: false })
    );
    await searchAuditEvents({ entityType: 'Department', entityId: 'dept-1' });
    expect(fetchMock.mock.calls[0]?.[0]).toBe(
      '/api/v1/governance/audit/events?targetEntityType=Department&targetEntityId=dept-1'
    );
  });

  it('B6c: SubscriptionDetailPanel preserves Cancelled status and disables Change Status', () => {
    const initialSubscription: SubscriptionDueSummaryDto = {
      id: 'sample-id',
      businessId: 'sample-businessId',
      serviceId: 'sample-serviceId',
      serviceName: 'sample-serviceName',
      planName: 'sample-planName',
      cycle: 'Monthly',
      expectedAmount: 2500,
      currencyCode: 'PHP',
      subscriptionStatus: 'Cancelled',
      verificationStatus: 'Verified',
      verifiedNextDueDate: '2026-12-31',
      calculatedDueStatus: 'Verified',
      rowVersion: 3
    };
    render(<SubscriptionDetailPanel initialSubscription={initialSubscription} />);
    expect(screen.getByText('Cancelled')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Change Status/i })).toBeDisabled();
  });
});
