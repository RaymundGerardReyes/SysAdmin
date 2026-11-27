import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { AccessAssignmentMatrix } from '@/features/access/assignments/components/access-assignment-matrix';

describe('AccessAssignmentMatrix integration', () => {
  it('removes an employee seat on a shared vendor account while preserving shared credential notice', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: async () => ({
          assignmentId: 'asg-1',
          serviceId: 'svc-1',
          serviceAccountId: 'sa-shared',
          employeeId: 'emp-1',
          status: 'Removed',
          rowVersion: 2
        })
      })
    );

    render(
      <AccessAssignmentMatrix
        initialAssignments={[
          {
            assignmentId: 'asg-1',
            serviceId: 'svc-1',
            serviceAccountId: 'sa-shared',
            accountIdentifier: 'design-team@canva.internal',
            isSharedAccount: true,
            employeeId: 'emp-1',
            employeeBusinessId: 'EMP-101',
            employeeFullName: 'Carlo Mendoza',
            accessRole: 'Editor',
            status: 'Active',
            grantedAtUtc: '2026-09-01T00:00:00Z',
            rowVersion: 1
          }
        ]}
      />
    );

    fireEvent.click(screen.getByRole('button', { name: /Remove seat for Carlo Mendoza/i }));
    expect(screen.getByText(/Shared Vendor Credential Safeguard/i)).toBeInTheDocument();

    fireEvent.change(screen.getByLabelText(/Revocation Audit Reason/i), {
      target: { value: 'Department transfer completed.' }
    });
    fireEvent.click(screen.getByRole('button', { name: /Revoke Employee Seat/i }));

    await waitFor(() => {
      expect(screen.getByText('Employee Seat: Removed')).toBeInTheDocument();
      expect(screen.getByText('Provider Account: Active')).toBeInTheDocument();
    });
    vi.unstubAllGlobals();
  });
});
