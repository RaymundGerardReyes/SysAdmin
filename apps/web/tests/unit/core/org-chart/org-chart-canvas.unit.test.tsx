import { afterEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { OrgChartCanvas } from '@/features/core/org-chart/components/org-chart-canvas';

afterEach(() => {
  vi.restoreAllMocks();
  vi.unstubAllGlobals();
});

describe('OrgChartCanvas live API integration', () => {
  it('loads departments and employees from Core APIs and renders interactive hierarchy controls', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL) => {
      const url = String(input);
      if (url.includes('/api/v1/core/departments')) {
        return new Response(
          JSON.stringify({
            items: [
              {
                id: 'dept-1',
                businessId: 'DEPT-001',
                name: 'Engineering',
                description: null,
                status: 'Active',
                parentDepartmentId: null,
                headEmployeeId: 'emp-1',
                headEmployeeName: 'Alice Reyes',
                rowVersion: 1
              }
            ],
            nextCursor: null,
            hasMore: false
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      if (url.includes('/api/v1/core/employees')) {
        return new Response(
          JSON.stringify({
            items: [
              {
                id: 'emp-1',
                businessId: 'EMP-001',
                derivedFullName: 'Alice Reyes',
                workEmail: 'alice@eduquest.test',
                departmentId: 'dept-1',
                departmentName: 'Engineering',
                jobTitle: 'VP Engineering',
                status: 'Active',
                duplicateReviewStatus: 'Clean',
                rowVersion: 1
              },
              {
                id: 'emp-2',
                businessId: 'EMP-002',
                derivedFullName: 'Ben Santos',
                workEmail: 'ben@eduquest.test',
                departmentId: 'dept-1',
                departmentName: 'Engineering',
                jobTitle: 'Staff Engineer',
                status: 'Active',
                duplicateReviewStatus: 'Clean',
                rowVersion: 1
              }
            ],
            nextCursor: null,
            hasMore: false
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      return new Response('{}', { status: 404 });
    });

    vi.stubGlobal('fetch', fetchMock);
    render(<OrgChartCanvas />);

    await waitFor(() => {
      expect(screen.getByText(/2 of 2 visible · 1 dept\(s\)/i)).toBeInTheDocument();
    });

    fireEvent.change(screen.getByPlaceholderText(/Search name, title, ID, or email/i), {
      target: { value: 'Ben' }
    });
    await waitFor(() => {
      expect(screen.getByText(/2 of 2 visible/i)).toBeInTheDocument();
    });

    fireEvent.change(screen.getByLabelText(/Chart layout direction/i), {
      target: { value: 'LR' }
    });
    expect((screen.getByLabelText(/Chart layout direction/i) as HTMLSelectElement).value).toBe('LR');
  });
});
