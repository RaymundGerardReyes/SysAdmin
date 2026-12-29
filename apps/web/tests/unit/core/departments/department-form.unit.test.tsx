import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { DepartmentForm } from '@/features/core/departments/components/department-form';

describe('DepartmentForm', () => {
  it('reserves the ID for the server and validates the department name', async () => {
    render(<DepartmentForm />);
    expect(screen.queryByLabelText(/Department Business ID/i)).toBeNull();
    fireEvent.click(screen.getByRole('button', { name: /Create Department/i }));
    expect(await screen.findByText(/Department name must be at least/i)).toBeInTheDocument();
    fireEvent.change(screen.getByLabelText(/Department Name/i), { target: { value: 'Engineering' } });
    expect(screen.queryByText(/Department name must be at least/i)).toBeNull();
  });

  it('submits valid payload with Idempotency-Key header and invokes onCreated', async () => {
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      status: 201,
      json: async () => ({ id: 'dept-1', businessId: 'DEPT-ENG01', name: 'Engineering', rowVersion: 1 })
    });
    vi.stubGlobal('fetch', fetchMock);
    const onCreated = vi.fn();

    render(<DepartmentForm onCreated={onCreated} />);
    fireEvent.change(screen.getByLabelText(/Department Name/i), { target: { value: 'Engineering' } });
    fireEvent.click(screen.getByRole('button', { name: /Create Department/i }));

    await waitFor(() => expect(onCreated).toHaveBeenCalledTimes(1));
    const [, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(JSON.parse(String(init.body)).businessId).toBeNull();
    expect((init.headers as Headers).get('Idempotency-Key')).toMatch(/^dept-create-/);
    vi.unstubAllGlobals();
  });
});
