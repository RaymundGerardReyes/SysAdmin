import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { QualityExceptionQueue } from '@/features/migration/quality/components/quality-exception-queue';

describe('QualityExceptionQueue integration', () => {
  it('triages a blocking quality exception with disposition and resolution notes', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: async () => ({
          id: 'ex-1',
          migrationRunId: null,
          ruleCode: 'DUPLICATE_PERSON',
          severity: 'Error',
          sourceSheetName: 'Employees',
          sourceRowNumber: 14,
          sourceBusinessKey: 'EMP-204',
          fieldName: 'workEmail',
          description: 'Duplicate work email in source tab.',
          isBlocking: true,
          disposition: 'CorrectedInSource',
          resolutionNotes: 'Deduplicated row 14 in staging manifest.',
          resolvedAtUtc: '2026-11-27T00:00:00Z',
          rowVersion: 2
        })
      })
    );

    render(
      <QualityExceptionQueue
        initialExceptions={[
          {
            id: 'ex-1',
            migrationRunId: null,
            ruleCode: 'DUPLICATE_PERSON',
            severity: 'Error',
            sourceSheetName: 'Employees',
            sourceRowNumber: 14,
            sourceBusinessKey: 'EMP-204',
            fieldName: 'workEmail',
            description: 'Duplicate work email in source tab.',
            isBlocking: true,
            disposition: 'Open',
            resolutionNotes: null,
            resolvedAtUtc: null,
            rowVersion: 1
          }
        ]}
      />
    );

    fireEvent.click(screen.getByRole('button', { name: /Triage exception DUPLICATE_PERSON row 14/i }));
    fireEvent.change(screen.getByLabelText(/Resolution Notes/i), {
      target: { value: 'Deduplicated row 14 in staging manifest.' }
    });
    fireEvent.click(screen.getByRole('button', { name: /Save Triage Decision/i }));

    await waitFor(() => {
      expect(screen.getByText('CorrectedInSource')).toBeInTheDocument();
    });
    vi.unstubAllGlobals();
  });
});
