import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AccessAssignmentMatrix } from '@/features/access/assignments/components/access-assignment-matrix';

const SA_UUID = '11111111-1111-4111-8111-111111111111';
const SVC_UUID = '22222222-2222-4222-8222-222222222222';
const EMP_ACTIVE_UUID = '33333333-3333-4333-8333-333333333333';
const EMP_OFFBOARDED_UUID = '44444444-4444-4444-8444-444444444444';

describe('AccessAssignmentMatrix integration', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
  });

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

    fireEvent.click(screen.getByRole('button', { name: /Remove access for Carlo Mendoza/i }));
    expect(screen.getByText(/Other people still use this login/i)).toBeInTheDocument();

    fireEvent.change(screen.getByLabelText(/Why are you removing access/i), {
      target: { value: 'Department transfer completed.' }
    });
    fireEvent.click(screen.getByLabelText(/does not sign them out/i));
    fireEvent.click(screen.getByRole('button', { name: /^Remove access$/i }));

    await waitFor(() => {
      expect(screen.getByText('Access: Removed')).toBeInTheDocument();
      expect(screen.getByText('Login: Active')).toBeInTheDocument();
    });
  });

  it('grants an employee seat by searching human business labels while submitting immutable UUIDs', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);

      if (url.includes('/api/v1/access/service-accounts')) {
        return {
          ok: true,
          status: 200,
          json: async () => [
            {
              id: SA_UUID,
              serviceId: SVC_UUID,
              serviceBusinessId: 'SVC-001',
              serviceName: 'Canva',
              accountIdentifier: 'design-team@canva.internal',
              displayLabel: 'Canva Design Shared',
              isSharedAccount: true,
              hasStoredPassword: false,
              externalStatus: 'Active',
              verificationStatus: 'Verified',
              verifiedAtUtc: '2026-09-01T00:00:00Z',
              activeAssignmentCount: 1,
              rowVersion: 1
            }
          ]
        };
      }

      if (url.includes('/api/v1/core/employees')) {
        return {
          ok: true,
          status: 200,
          json: async () => ({
            items: [
              {
                id: EMP_ACTIVE_UUID,
                businessId: 'EMP-102',
                derivedFullName: 'Ana Reyes',
                workEmail: 'ana.reyes@eduquest.internal',
                departmentId: 'dept-1',
                departmentName: 'Curriculum',
                jobTitle: 'Designer',
                status: 'Active',
                duplicateReviewStatus: 'Clear',
                rowVersion: 1
              },
              {
                id: EMP_OFFBOARDED_UUID,
                businessId: 'EMP-103',
                derivedFullName: 'Luis Cruz',
                workEmail: 'luis.cruz@eduquest.internal',
                departmentId: 'dept-1',
                departmentName: 'Curriculum',
                jobTitle: 'Former Designer',
                status: 'Offboarded',
                duplicateReviewStatus: 'Clear',
                rowVersion: 1
              }
            ],
            nextCursor: null,
            hasMore: false
          })
        };
      }

      if (url.includes('/api/v1/access/assignments/grant') && init?.method === 'POST') {
        return {
          ok: true,
          status: 201,
          json: async () => ({
            assignmentId: 'asg-2',
            serviceId: SVC_UUID,
            serviceAccountId: SA_UUID,
            employeeId: EMP_ACTIVE_UUID,
            accessRole: 'Editor',
            status: 'Active',
            rowVersion: 1
          })
        };
      }

      throw new Error(`Unexpected fetch call: ${url}`);
    });

    vi.stubGlobal('fetch', fetchMock);

    render(<AccessAssignmentMatrix initialAssignments={[]} />);

    fireEvent.click(screen.getByRole('button', { name: /Give people access/i }));

    // Wait for lookups to resolve
    const saInput = await screen.findByRole('combobox', { name: /^Login/i });
    fireEvent.focus(saInput);
    fireEvent.change(saInput, { target: { value: 'Canva' } });
    fireEvent.click(await screen.findByRole('option', { name: /Canva Design Shared/i }));

    const empInput = screen.getByRole('combobox', { name: /Employee/i });
    fireEvent.focus(empInput);

    // Offboarded employee is visible for transparency but disabled
    const offboardedOption = await screen.findByRole('option', { name: /Luis Cruz/i });
    expect(offboardedOption).toHaveAttribute('aria-disabled', 'true');

    fireEvent.change(empInput, { target: { value: 'EMP-102' } });
    fireEvent.click(await screen.findByRole('option', { name: /Ana Reyes/i }));

    fireEvent.change(screen.getByLabelText(/Role in this service/i), { target: { value: 'Editor' } });
    fireEvent.click(screen.getByRole('button', { name: 'Give access' }));

    await waitFor(() => {
      // Real metadata renders immediately without EMP-NEW placeholder
      expect(screen.getByText('Ana Reyes (EMP-102)')).toBeInTheDocument();
      expect(screen.getByText('design-team@canva.internal')).toBeInTheDocument();
    });

    // Verify wire contract still receives exact immutable UUIDs
    const grantCall = fetchMock.mock.calls.find(([url]) =>
      String(url).includes('/api/v1/access/assignments/grant')
    );
    expect(grantCall).toBeDefined();
    expect(JSON.parse(String(grantCall?.[1]?.body))).toEqual({
      serviceAccountId: SA_UUID,
      employeeId: EMP_ACTIVE_UUID,
      accessRole: 'Editor'
    });
  });
});
