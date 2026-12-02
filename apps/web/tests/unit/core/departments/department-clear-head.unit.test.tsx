import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { DepartmentListTable } from '@/features/core/departments/components/department-list-table';
import { EmployeeEditForm } from '@/features/core/employees/components/employee-edit-form';
import type { DepartmentDto } from '@/features/core/departments/api/departments.client';

afterEach(() => {
  vi.unstubAllGlobals();
});

const INITIAL_DEPARTMENTS: ReadonlyArray<DepartmentDto> = [
  {
    id: 'dept-1',
    businessId: 'DEPT-ENG01',
    name: 'Engineering',
    description: null,
    status: 'Active',
    parentDepartmentId: null,
    headEmployeeId: 'emp-9',
    headEmployeeName: 'Maria Reyes',
    rowVersion: 3
  }
];

describe('DepartmentListTable Clear Head & EmployeeEditForm submit guard', () => {
  it('clears department head via DELETE endpoint with expectedRowVersion and Idempotency-Key', async () => {
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => ({ departmentId: 'dept-1', rowVersion: 4 })
    });
    vi.stubGlobal('fetch', fetchMock);

    render(<DepartmentListTable initialDepartments={INITIAL_DEPARTMENTS} />);
    fireEvent.click(screen.getByRole('button', { name: /Clear head for Engineering/i }));

    await waitFor(() => expect(screen.getByText('Unassigned')).toBeInTheDocument());
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('/api/v1/core/departments/dept-1/head?expectedRowVersion=3');
    expect(init.method).toBe('DELETE');
    expect((init.headers as Headers).get('Idempotency-Key')).toMatch(/^dept-head-clear-/);
  });

  it('prevents duplicate EmployeeEditForm submissions while a request is in flight', async () => {
    let resolveFetch!: (value: unknown) => void;
    const fetchMock = vi.fn().mockImplementation(
      () =>
        new Promise((resolve) => {
          resolveFetch = resolve;
        })
    );
    vi.stubGlobal('fetch', fetchMock);
    const onCreated = vi.fn();

    render(
      <EmployeeEditForm
        defaultDepartmentId="11111111-1111-4111-8111-111111111111"
        onCreated={onCreated}
      />
    );

    fireEvent.change(screen.getByLabelText(/Employee ID/i), { target: { value: 'EMP-2001' } });
    fireEvent.change(screen.getByLabelText(/Work Email/i), { target: { value: 'alex@eduquest.internal' } });
    fireEvent.change(screen.getByLabelText(/First Name/i), { target: { value: 'Alex' } });
    fireEvent.change(screen.getByLabelText(/Last Name/i), { target: { value: 'Cruz' } });
    fireEvent.change(screen.getByLabelText(/Job Title/i), { target: { value: 'Engineer' } });

    const submitBtn = screen.getByRole('button', { name: /Save Employee Record/i });
    fireEvent.click(submitBtn);
    fireEvent.click(submitBtn);

    await waitFor(() => expect(fetchMock).toHaveBeenCalledTimes(1));
    expect(screen.getByRole('button', { name: /Saving Employee.../i })).toBeDisabled();

    resolveFetch({
      ok: true,
      status: 201,
      json: async () => ({
        id: 'emp-new',
        businessId: 'EMP-2001',
        derivedFullName: 'Alex Cruz',
        duplicateReviewStatus: 'Clear',
        rowVersion: 1
      })
    });

    await waitFor(() => expect(onCreated).toHaveBeenCalledTimes(1));
  });
});
