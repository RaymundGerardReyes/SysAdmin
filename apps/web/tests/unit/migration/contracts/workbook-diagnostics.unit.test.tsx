import { afterEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen } from '@testing-library/react';
import { WorkbookDiagnosticsPanel } from '@/features/migration/contracts/components/workbook-diagnostics-panel';

const respond = (body: unknown, status = 200) =>
  vi.spyOn(globalThis, 'fetch').mockResolvedValue(
    new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } })
  );

function checkBillingContract(tab: string) {
  render(<WorkbookDiagnosticsPanel />);
  fireEvent.change(screen.getByLabelText(/Schema Contract/i), { target: { value: 'BillingMonitorV1' } });
  fireEvent.change(screen.getByLabelText(/Workbook ID/i), { target: { value: 'wb-1' } });
  fireEvent.change(screen.getByLabelText(/Sheet Tab Name/i), { target: { value: tab } });
  fireEvent.change(screen.getByLabelText(/Observed Headers/i), { target: { value: 'A,B' } });
  fireEvent.change(screen.getByLabelText(/Non-Empty Row Count/i), { target: { value: '3' } });
  fireEvent.click(screen.getByRole('button', { name: /Run Workbook Inventory/i }));
}

describe('WorkbookDiagnosticsPanel contract checks', () => {
  afterEach(() => vi.restoreAllMocks());

  it('warns instead of reporting success when the headers do not match', async () => {
    respond({
      workbookId: 'wb-1', totalTabs: 1, totalRows: 3, inspectedAtUtc: '2026-12-29T00:00:00Z',
      tabs: [{ tabName: 'BillingMonitor', contractKey: 'BillingMonitorV1', headerFingerprint: 'fp', nonEmptyRowCount: 3, status: 'DriftBlocked' }]
    });
    checkBillingContract('BillingMonitor');
    expect(await screen.findByRole('alert')).toHaveTextContent('BillingMonitorV1: Headers changed');
  });

  it('explains a refused tab in terms of the tab', async () => {
    respond({
      status: 422, errorCode: 'SCHEMA_CONTRACT_TAB_MISMATCH', correlationId: 'c-1',
      detail: "Contract 'BillingMonitorV1' reads the 'BillingMonitor' tab, not 'Employees'. Nothing was recorded."
    }, 422);
    checkBillingContract('Employees');
    expect(await screen.findByText(/Nothing was recorded/i)).toBeInTheDocument();
    expect(screen.getByText(/Enter the tab this contract reads/i)).toBeInTheDocument();
  });
});
