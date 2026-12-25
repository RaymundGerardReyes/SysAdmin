import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { GrantAccessModal } from '@/features/access/assignments/components/grant-access-modal';

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' }
  });
}

describe('GrantAccessModal @mention + explicit Google Chat credential release opt-in', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('searches employee via @mention and issues credential release ONLY when checkbox is explicitly opted in', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
      const url = String(input);
      if (url.includes('/api/v1/access/service-accounts')) {
        return jsonResponse([
          {
            id: 'aaaa1111-1111-7111-8111-111111111111',
            serviceId: 'bbbb1111-1111-7111-8111-111111111111',
            serviceBusinessId: 'SVC-01',
            serviceName: 'Canva Pro',
            accountIdentifier: 'design@eduquest.org',
            displayLabel: 'Design Shared',
            isSharedAccount: true,
            credentialVaultRef: 'vault://CANVA/DESIGN_PASS',
            externalStatus: 'Active',
            verificationStatus: 'Verified',
            verifiedAtUtc: '2026-12-01T00:00:00Z',
            activeAssignmentCount: 0,
            rowVersion: 1
          }
        ]);
      }
      if (url.includes('/api/v1/core/employees')) {
        return jsonResponse({
          items: [
            {
              id: 'cccc1111-1111-7111-8111-111111111111',
              businessId: 'EMP-101',
              derivedFullName: 'Carlo Mendoza',
              workEmail: 'carlo@eduquest.org',
              departmentId: 'dddd1111-1111-7111-8111-111111111111',
              departmentName: 'Engineering',
              jobTitle: 'Engineer',
              status: 'Active',
              duplicateReviewStatus: 'Clear',
              rowVersion: 1
            }
          ],
          hasMore: false,
          nextCursor: null
        });
      }
      if (url.endsWith('/api/v1/access/assignments/grant') && init?.method === 'POST') {
        return jsonResponse(
          {
            assignmentId: 'eeee1111-1111-7111-8111-111111111111',
            serviceId: 'bbbb1111-1111-7111-8111-111111111111',
            serviceAccountId: 'aaaa1111-1111-7111-8111-111111111111',
            employeeId: 'cccc1111-1111-7111-8111-111111111111',
            accessRole: 'Member',
            status: 'Active',
            rowVersion: 1
          },
          201
        );
      }
      if (url.includes('/credential-releases') && init?.method === 'POST') {
        return jsonResponse(
          {
            releaseId: 'ffff1111-1111-7111-8111-111111111111',
            accessAssignmentId: 'eeee1111-1111-7111-8111-111111111111',
            serviceAccountId: 'aaaa1111-1111-7111-8111-111111111111',
            recipientEmployeeId: 'cccc1111-1111-7111-8111-111111111111',
            lifecycleStatus: 'Pending',
            expiresAtUtc: '2026-12-06T00:15:00Z',
            portalPath: '/access/credential-releases/ffff1111-1111-7111-8111-111111111111'
          },
          201
        );
      }
      return jsonResponse({}, 404);
    });

    const onGranted = vi.fn();
    const onClose = vi.fn();

    render(<GrantAccessModal open onClose={onClose} onGranted={onGranted} />);

    // Select vault-backed service account
    const saInput = await screen.findByRole('combobox', { name: /^Service Account/i });
    await waitFor(() => expect(saInput).not.toBeDisabled());
    fireEvent.focus(saInput);
    fireEvent.change(saInput, { target: { value: 'Canva' } });
    fireEvent.click(await screen.findByRole('option', { name: /Design Shared/i }));

    // Search employee with @mention
    const empInput = screen.getByRole('combobox', { name: /^Employee/i });
    fireEvent.focus(empInput);
    fireEvent.change(empInput, { target: { value: '@carlo' } });
    fireEvent.click(await screen.findByRole('option', { name: /Carlo Mendoza/i }));

    // Explicitly opt in to Google Chat credential distribution
    const checkbox = screen.getByRole('checkbox', {
      name: /Send credential access notification via Google Chat/i
    });
    expect(checkbox).not.toBeChecked();
    fireEvent.click(checkbox);
    expect(checkbox).toBeChecked();

    fireEvent.click(screen.getByRole('button', { name: /Grant Seat/i }));

    await waitFor(() => {
      expect(onGranted).toHaveBeenCalledWith(
        expect.objectContaining({
          assignmentId: 'eeee1111-1111-7111-8111-111111111111',
          employeeId: 'cccc1111-1111-7111-8111-111111111111',
          credentialReleaseId: 'ffff1111-1111-7111-8111-111111111111'
        })
      );
    });

    const releaseCall = fetchMock.mock.calls.find(
      ([u, init]) => String(u).includes('/credential-releases') && init?.method === 'POST'
    );
    expect(releaseCall).toBeDefined();
  });
});
