import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { SignOutButton } from '@/features/identity/auth/components/sign-out-button';
import { ApplicationUserTable } from '@/features/identity/users/components/application-user-table';
import type { ApplicationUserSummaryDto } from '@/features/identity/users/api/users.client';

afterEach(() => {
  vi.unstubAllGlobals();
});

const SAMPLE_USERS: ReadonlyArray<ApplicationUserSummaryDto> = [
  {
    id: 'usr-1',
    businessId: 'USR-101',
    email: 'active@eduquest.internal',
    displayName: 'Active Admin',
    status: 'Active',
    registryDesiredStatus: 'Enabled',
    employmentStanding: 'Active',
    linkedEmployeeId: null,
    hasGoogleIdentity: true,
    rowVersion: 2
  },
  {
    id: 'usr-2',
    businessId: 'USR-102',
    email: 'locked@eduquest.internal',
    displayName: 'Locked User',
    status: 'EmergencyDisabled',
    registryDesiredStatus: 'Enabled',
    employmentStanding: 'Active',
    linkedEmployeeId: null,
    hasGoogleIdentity: true,
    rowVersion: 4
  },
  {
    id: 'usr-3',
    businessId: 'USR-103',
    email: 'terminated@eduquest.internal',
    displayName: 'Former Staff',
    status: 'EmergencyDisabled',
    registryDesiredStatus: 'Disabled',
    employmentStanding: 'Terminated',
    linkedEmployeeId: null,
    hasGoogleIdentity: false,
    rowVersion: 3
  }
];

describe('ApplicationUserTable & SignOutButton', () => {
  it('renders Active badge, shows Reactivate only for non-terminated disabled users, and submits reactivate with Idempotency-Key', async () => {
    const fetchMock = vi.fn().mockImplementation(async (url: string) => {
      if (url.includes('/reactivate')) {
        return {
          ok: true,
          status: 200,
          json: async () => ({ id: 'usr-2', status: 'Active', rowVersion: 5 })
        };
      }
      return {
        ok: true,
        status: 200,
        json: async () => ({
          items: SAMPLE_USERS.map((u) => (u.id === 'usr-2' ? { ...u, status: 'Active', rowVersion: 5 } : u)),
          nextCursor: null,
          hasMore: false
        })
      };
    });
    vi.stubGlobal('fetch', fetchMock);

    render(<ApplicationUserTable initialUsers={SAMPLE_USERS} />);

    expect(screen.getByText('Active')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Emergency disable active@eduquest.internal/i })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /Reactivate locked@eduquest.internal/i })).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Reactivate terminated@eduquest.internal/i })).not.toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: /Reactivate locked@eduquest.internal/i }));
    fireEvent.change(screen.getByLabelText(/Audit Reason/i), {
      target: { value: 'Cleared incident review ticket INC-402' }
    });
    fireEvent.click(screen.getByRole('button', { name: /Confirm Audited Action/i }));

    await waitFor(() => expect(screen.getByRole('status')).toHaveTextContent(/Reactivated locked@eduquest.internal/i));

    const [reactivateUrl, reactivateInit] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(reactivateUrl).toBe('/api/v1/identity/users/usr-2/reactivate');
    expect(reactivateInit.method).toBe('POST');
    expect((reactivateInit.headers as Headers).get('Idempotency-Key')).toMatch(/^usr-reactivate-/);
  });

  it('calls POST /api/v1/identity/sessions/current/sign-out with Idempotency-Key and invokes onSignedOut', async () => {
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => ({ sessionId: 'sess-1', revoked: true })
    });
    vi.stubGlobal('fetch', fetchMock);
    const onSignedOut = vi.fn();

    render(<SignOutButton onSignedOut={onSignedOut} />);
    fireEvent.click(screen.getByRole('button', { name: /Sign Out/i }));

    await waitFor(() => expect(onSignedOut).toHaveBeenCalledTimes(1));
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('/api/v1/identity/sessions/current/sign-out');
    expect(init.method).toBe('POST');
    expect((init.headers as Headers).get('Idempotency-Key')).toMatch(/^auth-signout-/);
  });
});
