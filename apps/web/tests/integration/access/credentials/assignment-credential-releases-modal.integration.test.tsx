import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AccessAssignmentMatrix } from '@/features/access/assignments/components/access-assignment-matrix';

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' }
  });
}

describe('AccessAssignmentMatrix existing-seat credential release management', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('opens Credentials modal for an active seat, issues a new release, and revokes a pending release', async () => {
    let releasesState: unknown[] = [];

    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
      const url = String(input);
      if (url.endsWith('/credential-releases') && (!init?.method || init.method === 'GET')) {
        return jsonResponse(releasesState);
      }
      if (url.endsWith('/credential-releases') && init?.method === 'POST') {
        releasesState = [
          {
            releaseId: '99999999-9999-7999-8999-999999999999',
            accessAssignmentId: 'asgn-1',
            serviceId: 'svc-1',
            serviceName: 'Canva Pro',
            serviceAccountId: 'sa-1',
            accountIdentifier: 'design@eduquest.org',
            serviceAccountDisplayLabel: 'Design Shared',
            isSharedAccount: true,
            hasCredentialVaultRef: true,
            recipientEmployeeId: 'emp-1',
            recipientEmployeeBusinessId: 'EMP-101',
            recipientEmployeeFullName: 'Carlo Mendoza',
            accessRole: 'Editor',
            lifecycleStatus: 'Pending',
            issuedByActorId: 'admin@eduquest.org',
            createdAtUtc: '2026-12-06T00:00:00Z',
            expiresAtUtc: '2026-12-06T00:15:00Z',
            consumedAtUtc: null,
            revokedAtUtc: null,
            revocationReason: null,
            canCurrentActorRedeem: false,
            latestChatDelivery: null
          }
        ];
        return jsonResponse(
          {
            releaseId: '99999999-9999-7999-8999-999999999999',
            accessAssignmentId: 'asgn-1',
            serviceAccountId: 'sa-1',
            recipientEmployeeId: 'emp-1',
            lifecycleStatus: 'Pending',
            expiresAtUtc: '2026-12-06T00:15:00Z',
            portalPath: '/access/credential-releases/99999999-9999-7999-8999-999999999999'
          },
          201
        );
      }
      if (url.endsWith('/revoke') && init?.method === 'POST') {
        releasesState = [
          {
            ...(releasesState[0] as Record<string, unknown>),
            lifecycleStatus: 'Revoked',
            revokedAtUtc: '2026-12-06T00:02:00Z',
            revocationReason: 'Issued in error'
          }
        ];
        return jsonResponse({
          releaseId: '99999999-9999-7999-8999-999999999999',
          lifecycleStatus: 'Revoked',
          revokedAtUtc: '2026-12-06T00:02:00Z'
        });
      }
      return jsonResponse({}, 404);
    });

    render(
      <AccessAssignmentMatrix
        initialAssignments={[
          {
            assignmentId: 'asgn-1',
            serviceId: 'svc-1',
            serviceAccountId: 'sa-1',
            accountIdentifier: 'design@eduquest.org',
            isSharedAccount: true,
            employeeId: 'emp-1',
            employeeBusinessId: 'EMP-101',
            employeeFullName: 'Carlo Mendoza',
            accessRole: 'Editor',
            status: 'Active',
            grantedAtUtc: '2026-12-01T00:00:00Z',
            rowVersion: 1,
            externalAccountStatus: 'Active'
          }
        ]}
      />
    );

    fireEvent.click(screen.getByRole('button', { name: /Manage credential releases for Carlo Mendoza/i }));
    await screen.findByText(/No credential releases have been issued/i);

    fireEvent.click(screen.getByRole('button', { name: /Issue One-Time Credential Release/i }));
    await screen.findByTestId('issued-portal-path');
    await screen.findByTestId('release-lifecycle-status');
    expect(screen.getByTestId('release-lifecycle-status')).toHaveTextContent(/Pending/i);

    const reasonInput = screen.getByLabelText(/Revocation reason/i);
    fireEvent.change(reasonInput, { target: { value: 'Issued in error' } });
    fireEvent.click(screen.getByRole('button', { name: /Revoke Release/i }));

    await waitFor(() => {
      expect(screen.getByTestId('release-lifecycle-status')).toHaveTextContent(/Revoked/i);
    });
    expect(fetchMock.mock.calls.some(([u, init]) => String(u).endsWith('/revoke') && init?.method === 'POST')).toBe(true);
  });

  it('shows 1-click Google Chat DM Space linker when delivery is suppressed and saves mapping via PUT chat-identities', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
      const url = String(input);
      if (url.endsWith('/credential-releases')) {
        return jsonResponse([
          {
            releaseId: '99999999-9999-7999-8999-999999999998',
            accessAssignmentId: 'asgn-1',
            serviceId: 'svc-1',
            serviceName: 'Canva Pro',
            serviceAccountId: 'sa-1',
            accountIdentifier: 'design@eduquest.org',
            serviceAccountDisplayLabel: 'Design Shared',
            isSharedAccount: true,
            hasCredentialVaultRef: true,
            recipientEmployeeId: 'emp-1',
            recipientEmployeeBusinessId: 'EMP-101',
            recipientEmployeeFullName: 'Carlo Mendoza',
            accessRole: 'Editor',
            lifecycleStatus: 'Pending',
            issuedByActorId: 'admin@eduquest.org',
            createdAtUtc: '2026-12-06T00:00:00Z',
            expiresAtUtc: '2026-12-06T00:15:00Z',
            consumedAtUtc: null,
            revokedAtUtc: null,
            revocationReason: null,
            canCurrentActorRedeem: false,
            latestChatDelivery: {
              channel: 'GoogleChat',
              status: 'Suppressed',
              attemptNumber: 1,
              errorCode: 'CHAT_DM_NOT_INITIALIZED',
              safeErrorMessage: 'No existing Google Chat DM found for carlo@eduquest.org.',
              externalMessageId: null,
              attemptedAtUtc: '2026-12-06T00:00:02Z'
            }
          }
        ]);
      }
      if (url.includes('/api/v1/integrations/google-chat/spaces')) {
        return jsonResponse({
          spaces: [
            {
              spaceId: '2IZ96aAAAAE',
              spaceName: 'spaces/2IZ96aAAAAE',
              displayName: 'Carlo Mendoza (carlo@eduquest.org)',
              spaceType: 'DIRECT_MESSAGE',
              hasUnread: false,
              lastActiveTimeUtc: null,
              lastReadTimeUtc: null,
              counterpartyUserResourceName: 'users/555666777'
            }
          ],
          unreadSpaceCount: 0,
          nextPageToken: null
        });
      }
      if (url.endsWith('/api/v1/notifications/chat-identities/emp-1') && init?.method === 'PUT') {
        return jsonResponse({
          id: 'id-1',
          employeeId: 'emp-1',
          googleChatUserResourceName: 'users/555666777',
          directMessageSpaceName: 'spaces/2IZ96aAAAAE',
          resolutionSource: 'ManualSpaceLink',
          verifiedAtUtc: '2026-12-06T00:01:00Z',
          createdAtUtc: '2026-12-06T00:01:00Z',
          updatedAtUtc: null
        });
      }
      return jsonResponse({}, 404);
    });

    render(
      <AccessAssignmentMatrix
        initialAssignments={[
          {
            assignmentId: 'asgn-1',
            serviceId: 'svc-1',
            serviceAccountId: 'sa-1',
            accountIdentifier: 'design@eduquest.org',
            isSharedAccount: true,
            employeeId: 'emp-1',
            employeeBusinessId: 'EMP-101',
            employeeFullName: 'Carlo Mendoza',
            accessRole: 'Editor',
            status: 'Active',
            grantedAtUtc: '2026-12-01T00:00:00Z',
            rowVersion: 1,
            externalAccountStatus: 'Active'
          }
        ]}
      />
    );

    fireEvent.click(screen.getByRole('button', { name: /Manage credential releases for Carlo Mendoza/i }));
    await screen.findByTestId('employee-chat-space-linker');
    const saveBtn = await screen.findByRole('button', { name: /Save DM Link/i });
    fireEvent.click(saveBtn);

    await screen.findByText(/Linked Carlo Mendoza to/i);
    const putCall = fetchMock.mock.calls.find(
      ([u, init]) => String(u).endsWith('/api/v1/notifications/chat-identities/emp-1') && init?.method === 'PUT'
    );
    expect(putCall).toBeTruthy();
    expect(JSON.parse(String(putCall?.[1]?.body))).toMatchObject({
      googleChatUserResourceName: 'users/555666777',
      directMessageSpaceName: 'spaces/2IZ96aAAAAE',
      resolutionSource: 'ManualSpaceLink'
    });
  });
});
