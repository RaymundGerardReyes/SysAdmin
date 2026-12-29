import { render, screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { UserSessionsPanel } from '@/features/identity/users/components/user-sessions-panel';
import { describeDevice, describeSessionEnd, getSessionState } from '@/features/identity/users/session-presentation';
import type { UserSessionSummaryDto } from '@/features/identity/users/api/users.client';

const CHROME = 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/143.0.0.0 Safari/537.36';
const session = (overrides: Partial<UserSessionSummaryDto>): UserSessionSummaryDto => ({
  sessionId: crypto.randomUUID(), applicationUserId: 'u1', clientIpAddress: '127.0.0.1', userAgent: CHROME,
  issuedAtUtc: '2026-12-29T03:16:02.626053+00:00', expiresAtUtc: '2026-12-29T11:16:02.626053+00:00',
  revokedAtUtc: null, revocationReason: null, isActive: false, ...overrides
});

describe('Sign-in activity', () => {
  it('says a sign-in that reached its limit timed out, and is not revoked', () => {
    const expired = session({});
    expect(getSessionState(expired)).toBe('timed-out');
    expect(describeSessionEnd(expired, 'Asia/Manila')).toMatch(/Signed out automatically at the time limit, Dec 29, 2026, 7:16\sPM/);
  });

  it('separates signing out from having access ended, and keeps the reason', () => {
    const revokedAtUtc = '2026-12-29T05:00:00Z';
    expect(getSessionState(session({ revokedAtUtc, revocationReason: 'User self sign-out' }))).toBe('signed-out');
    const ended = session({ revokedAtUtc, revocationReason: 'SUSPENDED: Left the company' });
    expect(getSessionState(ended)).toBe('ended');
    expect(describeSessionEnd(ended)).toContain('Reason: SUSPENDED: Left the company');
  });

  it.each([
    [CHROME, 'Chrome on Windows'],
    [`${CHROME} Edg/143.0.0.0`, 'Edge on Windows'],
    ['Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 Version/18.0 Mobile/15E148 Safari/604.1', 'Safari on iPhone'],
    ['Mozilla/5.0 (Linux; Android 15) AppleWebKit/537.36 Chrome/143.0.0.0 Mobile Safari/537.36', 'Chrome on Android'],
    [null, 'Unknown device']
  ])('names the device for %s', (userAgent, expected) => {
    expect(describeDevice(userAgent)).toBe(expected);
  });

  it('shows current sign-ins first and folds the past ones away', () => {
    render(<UserSessionsPanel sessions={[session({}), session({ isActive: true }), session({ clientIpAddress: '10.0.0.8' })]} />);
    expect(screen.getByText(/Signed in now in 1 place\./)).toBeInTheDocument();
    expect(within(screen.getByRole('list', { name: 'Signed in now' })).getAllByRole('listitem')).toHaveLength(1);
    expect(screen.getByText('Past sign-ins (2)').closest('details')).not.toHaveAttribute('open');
    expect(screen.getByText('Network address 10.0.0.8')).toBeInTheDocument();
    expect(screen.queryByText(/Revoked/)).toBeNull();
  });
});
