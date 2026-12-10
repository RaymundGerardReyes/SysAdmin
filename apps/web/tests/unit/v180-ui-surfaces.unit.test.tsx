import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ExternalAccountStatusModal } from '@/features/access/accounts/components/external-account-status-modal';
import type { ServiceAccountDto } from '@/features/access/accounts/api/service-accounts.client';
import { AccessAssignmentMatrix } from '@/features/access/assignments/components/access-assignment-matrix';
import type { ServiceEmployeeAccessItemDto } from '@/features/access/assignments/api/assignments.client';
import { RebindGoogleIdentityModal } from '@/features/identity/users/components/rebind-google-identity-modal';
import type { ApplicationUserSummaryDto } from '@/features/identity/users/api/users.client';
import { EvaluateDueSweepButton } from '@/features/notifications/rules/components/evaluate-due-sweep-button';
import { WorkbookDiagnosticsPanel } from '@/features/migration/contracts/components/workbook-diagnostics-panel';

const jsonOk = (body: unknown) =>
  new Response(JSON.stringify(body), { status: 200, headers: { 'Content-Type': 'application/json' } });

describe('v1.8.0 newly wired UI action surfaces', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('ExternalAccountStatusModal posts numeric ExternalAccountStatus with Idempotency-Key', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonOk({ serviceAccountId: 'acc-1', externalStatus: 'Suspended', isSharedAccount: false, rowVersion: 4 })
    );
    const onUpdated = vi.fn();
    const account: ServiceAccountDto = {
      id: 'acc-1',
      serviceId: 'sample-serviceId',
      serviceBusinessId: 'sample-serviceBusinessId',
      serviceName: 'sample-serviceName',
      accountIdentifier: 'ops@github.com',
      displayLabel: 'sample-displayLabel',
      isSharedAccount: false,
      credentialVaultRef: 'sample-credentialVaultRef',
      externalStatus: 'Active',
      verificationStatus: 'sample-verificationStatus',
      verifiedAtUtc: 'sample-verifiedAtUtc',
      activeAssignmentCount: 1,
      rowVersion: 3
    };

    render(<ExternalAccountStatusModal account={account} onClose={() => {}} onUpdated={onUpdated} />);
    fireEvent.change(screen.getByLabelText(/Audit Reason/i), { target: { value: 'Vendor seat temporarily suspended.' } });
    fireEvent.click(screen.getByRole('button', { name: /Save Status/i }));

    await waitFor(() => expect(onUpdated).toHaveBeenCalledWith('acc-1', 'Suspended', 4));
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('/api/v1/access/service-accounts/acc-1/status');
    expect(JSON.parse(String(init.body))).toMatchObject({ newStatus: 2, expectedRowVersion: 3 });
    expect(new Headers(init.headers).get('Idempotency-Key')).toMatch(/^sa-status-/);
  });

  it('RebindGoogleIdentityModal posts newGoogleSubject and verifiedEmail to /rebind-google', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonOk({ userId: 'usr-1', newGoogleSubject: 'google-sub-999', revokedSessionsCount: 2, reboundAtUtc: '2026-12-05T00:00:00Z' })
    );
    const onRebound = vi.fn();
    const user: ApplicationUserSummaryDto = {
      id: 'usr-1',
      businessId: 'sample-businessId',
      email: 'admin@eduquest.internal',
      displayName: 'sample-displayName',
      status: 'Active',
      registryDesiredStatus: 'sample-registryDesiredStatus',
      employmentStanding: 'sample-employmentStanding',
      linkedEmployeeId: 'sample-linkedEmployeeId',
      hasGoogleIdentity: true,
      rowVersion: 2
    };

    render(<RebindGoogleIdentityModal user={user} onClose={() => {}} onRebound={onRebound} />);
    fireEvent.change(screen.getByLabelText(/New Google Subject/i), { target: { value: 'google-sub-999' } });
    fireEvent.change(screen.getByLabelText(/Mandatory Audit Reason/i), { target: { value: 'Workspace tenant migration approved.' } });
    fireEvent.click(screen.getByRole('button', { name: /Confirm Google Rebind/i }));

    await waitFor(() => expect(onRebound).toHaveBeenCalledWith('admin@eduquest.internal', 2));
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('/api/v1/identity/users/usr-1/rebind-google');
    expect(JSON.parse(String(init.body))).toMatchObject({
      newGoogleSubject: 'google-sub-999',
      verifiedEmail: 'admin@eduquest.internal'
    });
  });

  it('EvaluateDueSweepButton triggers POST /api/v1/notifications/evaluate-due and displays stats', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonOk({ evaluatedDate: '2026-12-05', subscriptionsInspected: 14, notificationsCreated: 3, deduplicatedSkips: 2 })
    );
    render(<EvaluateDueSweepButton />);
    fireEvent.click(screen.getByRole('button', { name: /Run Due-Date Sweep Now/i }));

    await waitFor(() => expect(screen.getByText('inspected 14 subscription(s), created 3 alert(s), skipped 2 duplicate(s)', { exact: false })).toBeInTheDocument());
  });

  it('AccessAssignmentMatrix renders real externalAccountStatus instead of hardcoded Active', () => {
    const row: ServiceEmployeeAccessItemDto = {
      assignmentId: 'asgn-1',
      serviceId: 'sample-serviceId',
      serviceAccountId: 'sample-serviceAccountId',
      accountIdentifier: 'shared@vendor.com',
      isSharedAccount: false,
      employeeId: 'sample-employeeId',
      employeeBusinessId: 'EMP-001',
      employeeFullName: 'Ada Lovelace',
      accessRole: 'sample-accessRole',
      status: 'Active',
      grantedAtUtc: '2026-12-05T00:00:00Z',
      rowVersion: 1,
      externalAccountStatus: 'Suspended'
    };
    render(<AccessAssignmentMatrix initialAssignments={[row]} />);
    expect(screen.getByText(/Suspended/i)).toBeInTheDocument();
  });

  it('WorkbookDiagnosticsPanel triggers /contracts/inventory and /quality-exceptions/profile', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
      const url = String(input);
      if (url.endsWith('/inventory')) {
        return jsonOk({
          workbookId: 'workbook-master-01', totalTabs: 1, totalRows: 10, inspectedAtUtc: '2026-12-05T00:00:00Z',
          tabs: [{ tabName: 'Employees', contractKey: 'EmployeesV1', headerFingerprint: 'fp-1', nonEmptyRowCount: 10, status: 'Valid' }]
        });
      }
      return jsonOk({ totalFindingsRecorded: 1, blockingCount: 1, warningCount: 0, gateVerdict: 'BLOCK' });
    });

    render(<WorkbookDiagnosticsPanel />);
    fireEvent.change(screen.getByLabelText(/Workbook ID/i), { target: { value: 'workbook-master-01' } });
    fireEvent.change(screen.getByLabelText(/Sheet Tab Name/i), { target: { value: 'Employees' } });
    fireEvent.change(screen.getByLabelText(/Observed Headers/i), { target: { value: 'EmployeeBusinessId,FirstName,LastName,WorkEmail' } });
    fireEvent.change(screen.getByLabelText(/Non-Empty Row Count/i), { target: { value: '10' } });
    fireEvent.change(screen.getByLabelText(/Quality Rule Code/i), { target: { value: 'EQ-DUP-ID' } });
    fireEvent.change(screen.getByLabelText(/Field Name/i), { target: { value: 'EmployeeBusinessId' } });
    fireEvent.change(screen.getByLabelText(/Source Sheet Name/i), { target: { value: 'Employees' } });
    fireEvent.change(screen.getByLabelText(/Source Row Number/i), { target: { value: '2' } });
    fireEvent.change(screen.getByLabelText(/Finding Description/i), { target: { value: 'Duplicate ID found in source workbook' } });
    fireEvent.click(screen.getByRole('button', { name: /Run Workbook Inventory/i }));
    await waitFor(() => expect(screen.getByText(/Inventory recorded for workbook-master-01/i)).toBeInTheDocument());

    fireEvent.click(screen.getByRole('button', { name: /Run Data Quality Profiler/i }));
    await waitFor(() => expect(screen.getByText(/Gate verdict: BLOCK/i)).toBeInTheDocument());
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });
});
