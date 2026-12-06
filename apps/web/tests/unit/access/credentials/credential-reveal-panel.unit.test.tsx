import { act, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CredentialRevealPanel } from '@/features/access/credentials/components/credential-reveal-panel';

function jsonResponse(body: unknown, status = 200) {
  return new Response(JSON.stringify(body), {
    status,
    headers: { 'content-type': 'application/json' }
  });
}

const SAMPLE_RELEASE = {
  releaseId: 'aaaaaaaa-aaaa-7aaa-8aaa-aaaaaaaaaaaa',
  accessAssignmentId: 'bbbbbbbb-bbbb-7bbb-8bbb-bbbbbbbbbbbb',
  serviceId: 'cccccccc-cccc-7ccc-8ccc-cccccccccccc',
  serviceName: 'Canva Pro',
  serviceAccountId: 'dddddddd-dddd-7ddd-8ddd-dddddddddddd',
  accountIdentifier: 'design@eduquest.org',
  serviceAccountDisplayLabel: 'Design Team Shared',
  isSharedAccount: true,
  hasCredentialVaultRef: true,
  recipientEmployeeId: '11111111-1111-7111-8111-111111111111',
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
  canCurrentActorRedeem: true,
  latestChatDelivery: {
    channel: 'GoogleChat',
    status: 'Delivered',
    attemptNumber: 1,
    errorCode: null,
    safeErrorMessage: null,
    externalMessageId: 'spaces/AAA/messages/msg1',
    attemptedAtUtc: '2026-12-06T00:00:05Z'
  }
};

describe('CredentialRevealPanel security and masking behavior', () => {
  afterEach(() => {
    vi.restoreAllMocks();
    vi.useRealTimers();
    localStorage.clear();
    sessionStorage.clear();
  });

  it('renders metadata, redeems masked by default, toggles visibility, auto-clears, and never writes browser storage', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
      const url = String(input);
      if (url.endsWith('/redeem') && init?.method === 'POST') {
        return jsonResponse({
          releaseId: SAMPLE_RELEASE.releaseId,
          accessAssignmentId: SAMPLE_RELEASE.accessAssignmentId,
          serviceId: SAMPLE_RELEASE.serviceId,
          serviceName: SAMPLE_RELEASE.serviceName,
          serviceAccountId: SAMPLE_RELEASE.serviceAccountId,
          accountIdentifier: SAMPLE_RELEASE.accountIdentifier,
          serviceAccountDisplayLabel: SAMPLE_RELEASE.serviceAccountDisplayLabel,
          accessRole: SAMPLE_RELEASE.accessRole,
          recipientEmployeeFullName: SAMPLE_RELEASE.recipientEmployeeFullName,
          secretValue: 'Ephem3ral-Test-Secret!',
          consumedAtUtc: '2026-12-06T00:01:00Z'
        });
      }
      return jsonResponse(SAMPLE_RELEASE);
    });

    render(<CredentialRevealPanel releaseId={SAMPLE_RELEASE.releaseId} autoClearMs={50} />);

    await screen.findByText(/Canva Pro/i);
    expect(screen.getByText(/Carlo Mendoza/i)).toBeInTheDocument();
    expect(screen.getByTestId('chat-delivery-status')).toHaveTextContent(/Delivered/i);

    fireEvent.click(screen.getByRole('button', { name: /Redeem One-Time Credential/i }));

    const secretInput = (await screen.findByTestId('revealed-secret-input')) as HTMLInputElement;
    expect(secretInput.type).toBe('password');
    expect(secretInput.value).toBe('Ephem3ral-Test-Secret!');

    // Toggle reveal & back to masked
    fireEvent.click(screen.getByRole('button', { name: /Show Password/i }));
    expect(secretInput.type).toBe('text');
    fireEvent.click(screen.getByRole('button', { name: /Hide Password/i }));
    expect(secretInput.type).toBe('password');

    // Never persisted in browser storage
    expect(localStorage.length).toBe(0);
    expect(sessionStorage.length).toBe(0);

    // Auto-clears after timeout
    await waitFor(() => {
      expect(screen.queryByTestId('revealed-secret-input')).not.toBeInTheDocument();
    });
    expect(screen.getByTestId('secret-cleared-notice')).toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });

  it('blocks redemption UI when release is expired or revoked', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      jsonResponse({
        ...SAMPLE_RELEASE,
        lifecycleStatus: 'Revoked',
        revokedAtUtc: '2026-12-06T00:05:00Z',
        revocationReason: 'Access assignment removed',
        canCurrentActorRedeem: false
      })
    );

    render(<CredentialRevealPanel releaseId={SAMPLE_RELEASE.releaseId} />);

    await screen.findByText(/Access assignment removed/i);
    expect(screen.queryByRole('button', { name: /Redeem One-Time Credential/i })).not.toBeInTheDocument();
    expect(screen.getByTestId('cannot-redeem-reason')).toHaveTextContent(/revoked/i);
  });
});
