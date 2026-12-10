import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { ControlledSheetImportWizard } from '@/features/migration/rehearsals/components/controlled-sheet-import-wizard';

describe('Wave C (v1.6.0) Controlled Live Migration Cutover wizard integration', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('unlocks Step 4 only after a balanced Passed dry-run rehearsal and submits locked manifestHash with Idempotency-Key', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
      const url = String(input);
      if (url.endsWith('/api/v1/migration/rehearsals')) {
        return new Response(
          JSON.stringify({
            runId: 'run-dry-1',
            workbookId: 'eduquest-ops-master-v2',
            manifestHash: 'sha256-rehearsal-manifest',
            isDryRun: true,
            sourceRowCount: 10,
            stagedValidCount: 10,
            quarantinedExceptionCount: 0,
            skippedEmptyCount: 0,
            unresolvedBlockingCount: 0,
            isCountEquationBalanced: true,
            status: 'Passed',
            summaryNotes: 'Balanced dry-run PASS',
            startedAtUtc: '2026-12-05T00:00:00Z',
            completedAtUtc: '2026-12-05T00:00:05Z'
          }),
          { status: 201, headers: { 'Content-Type': 'application/json' } }
        );
      }
      if (url.endsWith('/api/v1/migration/rehearsals/cutover')) {
        return new Response(
          JSON.stringify({
            runId: 'run-live-1',
            workbookId: 'eduquest-ops-master-v2',
            manifestHash: 'sha256-rehearsal-manifest',
            isDryRun: false,
            sourceRowCount: 10,
            stagedValidCount: 10,
            quarantinedExceptionCount: 0,
            skippedEmptyCount: 0,
            unresolvedBlockingCount: 0,
            isCountEquationBalanced: true,
            status: 'Passed',
            summaryNotes: 'Live cutover committed',
            startedAtUtc: '2026-12-05T00:01:00Z',
            completedAtUtc: '2026-12-05T00:01:05Z'
          }),
          { status: 201, headers: { 'Content-Type': 'application/json' } }
        );
      }
      return new Response('{}', { status: 404 });
    });

    render(<ControlledSheetImportWizard />);
    fireEvent.change(screen.getByLabelText(/Workbook ID/i), { target: { value: 'eduquest-ops-master-v2' } });
    fireEvent.change(screen.getByLabelText(/Manifest Hash/i), { target: { value: 'sha256-rehearsal-manifest' } });
    fireEvent.change(screen.getByLabelText(/Source Row Count/i), { target: { value: '10' } });
    fireEvent.change(screen.getByLabelText(/Staged Valid Count/i), { target: { value: '10' } });
    fireEvent.change(screen.getByLabelText(/Quarantined Row Count/i), { target: { value: '0' } });
    fireEvent.change(screen.getByLabelText(/Skipped Empty Row Count/i), { target: { value: '0' } });

    const cutoverBtn = screen.getByRole('button', { name: /execute controlled live cutover/i });
    expect(cutoverBtn).toBeDisabled();

    fireEvent.click(screen.getByRole('button', { name: /execute migration rehearsal/i }));
    await waitFor(() => expect(cutoverBtn).not.toBeDisabled());

    fireEvent.change(screen.getByLabelText(/live cutover audit reason/i), {
      target: { value: 'Approved production cutover ticket CHG-160' }
    });
    fireEvent.click(cutoverBtn);

    await waitFor(() => expect(screen.getByText(/Live Cutover Passed: run-live-1/i)).toBeInTheDocument());

    const cutoverCall = fetchMock.mock.calls.find(([u]) => String(u).endsWith('/rehearsals/cutover'));
    expect(cutoverCall).toBeTruthy();
    const headers = new Headers(cutoverCall?.[1]?.headers);
    expect(headers.get('Idempotency-Key')).toMatch(/^mig-cutover-/);
    expect(JSON.parse(String(cutoverCall?.[1]?.body))).toMatchObject({
      workbookId: 'eduquest-ops-master-v2',
      manifestHash: 'sha256-rehearsal-manifest',
      auditReason: 'Approved production cutover ticket CHG-160'
    });
  });

  it('surfaces 409 MIGRATION_MANIFEST_DRIFT clearly when the live workbook changed after rehearsal', async () => {
    vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
      const url = String(input);
      if (url.endsWith('/api/v1/migration/rehearsals')) {
        return new Response(
          JSON.stringify({
            runId: 'run-dry-2',
            workbookId: 'eduquest-ops-master-v2',
            manifestHash: 'sha256-rehearsal-manifest',
            isDryRun: true,
            sourceRowCount: 10,
            stagedValidCount: 10,
            quarantinedExceptionCount: 0,
            skippedEmptyCount: 0,
            unresolvedBlockingCount: 0,
            isCountEquationBalanced: true,
            status: 'Passed',
            summaryNotes: 'Balanced dry-run PASS',
            startedAtUtc: '2026-12-05T00:00:00Z',
            completedAtUtc: '2026-12-05T00:00:05Z'
          }),
          { status: 201, headers: { 'Content-Type': 'application/json' } }
        );
      }
      return new Response(
        JSON.stringify({
          status: 409,
          errorCode: 'MIGRATION_MANIFEST_DRIFT',
          title: 'Conflict',
          detail: 'Live workbook hash does not match approved rehearsal manifest.',
          correlationId: 'corr-drift-1'
        }),
        { status: 409, headers: { 'Content-Type': 'application/problem+json' } }
      );
    });

    render(<ControlledSheetImportWizard />);
    fireEvent.change(screen.getByLabelText(/Workbook ID/i), { target: { value: 'eduquest-ops-master-v2' } });
    fireEvent.change(screen.getByLabelText(/Manifest Hash/i), { target: { value: 'sha256-rehearsal-manifest' } });
    fireEvent.change(screen.getByLabelText(/Source Row Count/i), { target: { value: '10' } });
    fireEvent.change(screen.getByLabelText(/Staged Valid Count/i), { target: { value: '10' } });
    fireEvent.change(screen.getByLabelText(/Quarantined Row Count/i), { target: { value: '0' } });
    fireEvent.change(screen.getByLabelText(/Skipped Empty Row Count/i), { target: { value: '0' } });
    fireEvent.click(screen.getByRole('button', { name: /execute migration rehearsal/i }));
    const cutoverBtn = screen.getByRole('button', { name: /execute controlled live cutover/i });
    await waitFor(() => expect(cutoverBtn).not.toBeDisabled());

    fireEvent.change(screen.getByLabelText(/live cutover audit reason/i), {
      target: { value: 'Attempt cutover after workbook edit' }
    });
    fireEvent.click(cutoverBtn);

    await waitFor(() => expect(screen.getByText(/MIGRATION_MANIFEST_DRIFT/i)).toBeInTheDocument());
  });
});
