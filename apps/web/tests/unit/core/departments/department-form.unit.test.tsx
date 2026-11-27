import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { DepartmentForm } from '@/features/core/departments/components/department-form';

describe('DepartmentForm', () => {
  it('validates canonical DEPT-* business ID on submit and clears field error on input', async () => {
    render(<DepartmentForm />);

    fireEvent.change(screen.getByLabelText(/Department Business ID/i), {
      target: { value: 'bad-id' }
    });
    fireEvent.change(screen.getByLabelText(/Department Name/i), {
      target: { value: 'Platform Engineering' }
    });
    fireEvent.click(screen.getByRole('button', { name: /Create Department/i }));

    expect(await screen.findByText(/Must match DEPT-<ALPHANUMERIC> format/i)).toBeInTheDocument();

    fireEvent.change(screen.getByLabelText(/Department Business ID/i), {
      target: { value: 'DEPT-ENG01' }
    });

    await waitFor(() => {
      expect(screen.queryByText(/Must match DEPT-<ALPHANUMERIC> format/i)).not.toBeInTheDocument();
    });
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
    fireEvent.change(screen.getByLabelText(/Department Business ID/i), { target: { value: 'DEPT-ENG01' } });
    fireEvent.change(screen.getByLabelText(/Department Name/i), { target: { value: 'Engineering' } });
    fireEvent.click(screen.getByRole('button', { name: /Create Department/i }));

    await waitFor(() => expect(onCreated).toHaveBeenCalledTimes(1));
    const [, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect((init.headers as Headers).get('Idempotency-Key')).toMatch(/^dept-create-/);
    vi.unstubAllGlobals();
  });
});
