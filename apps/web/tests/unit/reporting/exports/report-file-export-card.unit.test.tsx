import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { ReportFileExportCard } from '@/features/reporting/exports/components/report-file-export-card';

describe('ReportFileExportCard (.xlsx, .csv, .pdf, .docx)', () => {
  const origCreateObjectUrl = URL.createObjectURL;
  const origRevokeObjectUrl = URL.revokeObjectURL;

  beforeEach(() => {
    vi.restoreAllMocks();
  });

  afterEach(() => {
    Object.defineProperty(URL, 'createObjectURL', { value: origCreateObjectUrl, configurable: true, writable: true });
    Object.defineProperty(URL, 'revokeObjectURL', { value: origRevokeObjectUrl, configurable: true, writable: true });
    vi.unstubAllGlobals();
  });

  it('previews KPIs for users-access-summary and downloads monthly purchases as XLSX', async () => {
    const createObjectUrl = vi.fn(() => 'blob:mock-report');
    const revokeObjectUrl = vi.fn();
    Object.defineProperty(URL, 'createObjectURL', { value: createObjectUrl, configurable: true, writable: true });
    Object.defineProperty(URL, 'revokeObjectURL', { value: revokeObjectUrl, configurable: true, writable: true });

    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.includes('/api/v1/reporting/exports/files/users-access-summary/preview')) {
        return new Response(
          JSON.stringify({
            reportKey: 'users-access-summary',
            title: 'Users & System Access Coverage Report',
            subtitle: 'Active application users & provisioned systems',
            periodLabel: '2026-12-06',
            primaryRowCount: 12,
            sectionCount: 3,
            kpis: [
              { label: 'Total Users', value: '12', detail: '11 active' },
              { label: 'Users With Access', value: '9', detail: '3 with 0 accesses' }
            ],
            generatedAtUtc: '2026-12-06T12:00:00Z'
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      if (url.includes('/api/v1/reporting/exports/files/monthly-system-purchases?') && url.includes('format=xlsx')) {
        return new Response(new Uint8Array([0x50, 0x4b, 0x03, 0x04]), {
          status: 200,
          headers: {
            'Content-Type': 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet',
            'Content-Disposition': 'attachment; filename="eduquest-monthly-system-purchases-2026-12.xlsx"'
          }
        });
      }
      return new Response('{}', { status: 404 });
    });

    vi.stubGlobal('fetch', fetchMock);
    render(<ReportFileExportCard />);

    fireEvent.click(screen.getByRole('button', { name: 'Preview Metrics' }));
    await waitFor(() => {
      expect(screen.getByText('Users With Access')).toBeInTheDocument();
      expect(screen.getByText('9')).toBeInTheDocument();
    });

    fireEvent.change(screen.getByLabelText(/Report Dataset/i), {
      target: { value: 'monthly-system-purchases' }
    });
    expect(screen.getByLabelText(/Year/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/Month/i)).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'Export Excel (.xlsx)' }));
    await waitFor(() => {
      expect(screen.getByText(/Downloaded eduquest-monthly-system-purchases-2026-12\.xlsx/i)).toBeInTheDocument();
    });
    expect(createObjectUrl).toHaveBeenCalledTimes(1);
    expect(revokeObjectUrl).toHaveBeenCalledTimes(1);
  });
});
