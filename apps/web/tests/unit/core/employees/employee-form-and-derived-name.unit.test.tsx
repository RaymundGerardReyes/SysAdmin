import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { EmployeeEditForm } from '@/features/core/employees/components/employee-edit-form';
import { derivePreviewFullName } from '@/features/core/employees/schemas/employee-form.schema';

describe('EmployeeEditForm & derivePreviewFullName', () => {
  it('computes canonical full name preview trimming blank optional parts', () => {
    expect(
      derivePreviewFullName({
        firstName: '  Maria ',
        middleName: '  Santos ',
        lastName: ' Reyes ',
        suffix: ''
      })
    ).toBe('Maria Santos Reyes');
  });

  it('renders live read-only preview and blocks endDate earlier than startDate', async () => {
    render(<EmployeeEditForm defaultDepartmentId="11111111-1111-4111-8111-111111111111" />);

    fireEvent.change(screen.getByLabelText(/Employee ID/i), { target: { value: 'EMP-1001' } });
    fireEvent.change(screen.getByLabelText(/Work Email/i), { target: { value: 'maria@eduquest.internal' } });
    fireEvent.change(screen.getByLabelText(/First Name/i), { target: { value: 'Maria' } });
    fireEvent.change(screen.getByLabelText(/Last Name/i), { target: { value: 'Reyes' } });
    fireEvent.change(screen.getByLabelText(/Job Title/i), { target: { value: 'Operations Lead' } });
    fireEvent.change(screen.getByLabelText(/Start Date/i), { target: { value: '2026-05-10' } });
    fireEvent.change(screen.getByLabelText(/End Date/i), { target: { value: '2026-05-01' } });

    expect(screen.getByText('Maria Reyes')).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Save Employee Record/i }));
    expect(
      await screen.findByText(/Employment end date must be on or after the start date/i)
    ).toBeInTheDocument();
  });
});
