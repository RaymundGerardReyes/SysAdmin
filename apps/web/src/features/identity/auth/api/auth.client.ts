import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type GoogleLoginSessionDto = ApiSchema<'GoogleLoginSessionDto'>;
export type CurrentSessionDetails = ApiSchema<'CurrentSessionDetails'>;
export type SignOutSessionDto = ApiSchema<'SignOutSessionDto'>;

/**
 * Prevents open-redirect vulnerabilities by enforcing relative internal workspace paths only.
 */
export function sanitizeReturnToPath(rawReturnTo: string | null | undefined): string {
  if (!rawReturnTo) return '/overview';
  const trimmed = rawReturnTo.trim();
  if (!trimmed.startsWith('/') || trimmed.startsWith('//') || trimmed.includes('\\')) {
    return '/overview';
  }
  try {
    const parsed = new URL(trimmed, 'https://eduquest.internal');
    if (parsed.origin !== 'https://eduquest.internal') {
      return '/overview';
    }
    if (parsed.pathname === '/login' || parsed.pathname.startsWith('/api/')) {
      return '/overview';
    }
    return `${parsed.pathname}${parsed.search}`;
  } catch {
    return '/overview';
  }
}

export function completeGoogleLogin(idToken: string): Promise<GoogleLoginSessionDto> {
  return browserApiFetch<GoogleLoginSessionDto>('/api/v1/auth/google/complete-login', {
    method: 'POST',
    body: { idToken },
    idempotencyPrefix: 'auth-login'
  });
}

export function bindFirstLoginGoogleIdentity(idToken: string): Promise<GoogleLoginSessionDto> {
  return browserApiFetch<GoogleLoginSessionDto>('/api/v1/auth/google/bind-first-login', {
    method: 'POST',
    body: { idToken },
    idempotencyPrefix: 'auth-bind'
  });
}

export function fetchCurrentSession(): Promise<CurrentSessionDetails> {
  return browserApiFetch<CurrentSessionDetails>('/api/v1/identity/sessions/current');
}

export function signOutCurrentSession(): Promise<SignOutSessionDto> {
  return browserApiFetch<SignOutSessionDto>('/api/v1/identity/sessions/current/sign-out', {
    method: 'POST',
    idempotencyPrefix: 'auth-signout'
  });
}
