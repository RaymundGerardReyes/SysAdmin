import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { sanitizeReturnToPath } from '@/features/identity/auth/api/auth.client';
import { GoogleLoginCard } from '@/features/identity/auth/components/google-login-card';

describe('GoogleLoginCard & sanitizeReturnToPath', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    delete (window as unknown as { google?: unknown }).google;
  });

  it('blocks external, protocol-relative, backslash, and login-loop returnTo paths', () => {
    expect(sanitizeReturnToPath('https://evil.example/steal')).toBe('/overview');
    expect(sanitizeReturnToPath('//evil.example/steal')).toBe('/overview');
    expect(sanitizeReturnToPath('/\\evil.example')).toBe('/overview');
    expect(sanitizeReturnToPath('/login')).toBe('/overview');
    expect(sanitizeReturnToPath('/core/employees?tab=360')).toBe('/core/employees?tab=360');
  });

  it('authenticates via Google Identity Services, binds unbound first-time identity, and redirects to sanitized internal path', async () => {
    let credentialCallback: ((resp: { credential?: string }) => void) | undefined;

    (window as unknown as { google: unknown }).google = {
      accounts: {
        id: {
          initialize: vi.fn((cfg: { callback: (resp: { credential?: string }) => void }) => {
            credentialCallback = cfg.callback;
          }),
          renderButton: vi.fn((el: HTMLElement) => {
            const btn = document.createElement('button');
            btn.type = 'button';
            btn.textContent = 'Continue with Google';
            btn.onclick = () =>
              credentialCallback?.({ credential: 'eyJhbGciOiJSUzI1NiIsInR5cCI6IkpXVCJ9.valid.sig' });
            el.appendChild(btn);
          }),
          prompt: vi.fn()
        }
      }
    };

    const fetchMock = vi
      .fn()
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            status: 404,
            title: 'Resource Not Found',
            detail: 'This Google identity has not completed first-login binding.',
            errorCode: 'GOOGLE_IDENTITY_NOT_BOUND',
            correlationId: 'corr-404'
          }),
          { status: 404, headers: { 'Content-Type': 'application/problem+json' } }
        )
      )
      .mockResolvedValueOnce(
        new Response(
          JSON.stringify({
            sessionId: 'sess-123',
            userId: 'usr-1',
            userBusinessId: 'USR-01',
            email: 'admin@eduquest.internal',
            expiresAtUtc: '2026-12-01T00:00:00Z',
            wasFirstTimeBind: true
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        )
      );
    vi.stubGlobal('fetch', fetchMock);

    const onAuthenticated = vi.fn();
    render(
      <GoogleLoginCard
        googleClientId="test-client-id.apps.googleusercontent.com"
        returnTo="//attacker.invalid/phish"
        onAuthenticated={onAuthenticated}
      />
    );

    const googleBtn = await screen.findByRole('button', { name: /Continue with Google/i });
    fireEvent.click(googleBtn);

    const confirmBindBtn = await screen.findByRole('button', { name: /Confirm & Link Account/i });
    fireEvent.click(confirmBindBtn);

    await waitFor(() => expect(onAuthenticated).toHaveBeenCalledWith('/overview', 'sess-123'));
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });
});
