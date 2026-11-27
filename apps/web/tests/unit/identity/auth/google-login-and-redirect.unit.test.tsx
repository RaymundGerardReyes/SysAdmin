import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { sanitizeReturnToPath } from '@/features/identity/auth/api/auth.client';
import { GoogleLoginCard } from '@/features/identity/auth/components/google-login-card';

describe('GoogleLoginCard & sanitizeReturnToPath', () => {
  it('blocks external, protocol-relative, backslash, and login-loop returnTo paths', () => {
    expect(sanitizeReturnToPath('https://evil.example/steal')).toBe('/overview');
    expect(sanitizeReturnToPath('//evil.example/steal')).toBe('/overview');
    expect(sanitizeReturnToPath('/\\evil.example')).toBe('/overview');
    expect(sanitizeReturnToPath('/login')).toBe('/overview');
    expect(sanitizeReturnToPath('/core/employees?tab=360')).toBe('/core/employees?tab=360');
  });

  it('authenticates via Google OIDC assertion and redirects only to sanitized internal path', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: async () => ({
          sessionId: 'sess-123',
          userId: 'usr-1',
          userBusinessId: 'USR-01',
          email: 'admin@eduquest.internal',
          expiresAtUtc: '2026-12-01T00:00:00Z',
          wasFirstTimeBind: false
        })
      })
    );
    const onAuthenticated = vi.fn();

    render(<GoogleLoginCard returnTo="//attacker.invalid/phish" onAuthenticated={onAuthenticated} />);
    fireEvent.change(screen.getByLabelText(/Google Workspace OIDC Assertion/i), {
      target: { value: 'eyJhbGciOiJSUzI1NiIsInR5cCI6IkpXVCJ9.validtoken' }
    });
    fireEvent.click(screen.getByRole('button', { name: /Sign in with Google Workspace/i }));

    await waitFor(() => expect(onAuthenticated).toHaveBeenCalledWith('/overview', 'sess-123'));
    vi.unstubAllGlobals();
  });
});
