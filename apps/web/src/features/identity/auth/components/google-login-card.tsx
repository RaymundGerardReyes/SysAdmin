'use client';

import { useCallback, useEffect, useState, type FormEvent } from 'react';
import Script from 'next/script';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import {
  bindFirstLoginGoogleIdentity,
  completeGoogleLogin,
  sanitizeReturnToPath
} from '../api/auth.client';
import {
  useGoogleIdentityButton,
  type GoogleCredentialResponse
} from '../hooks/use-google-identity-button';

export interface GoogleLoginCardProps {
  readonly returnTo?: string | null;
  readonly reason?: string | null;
  readonly googleClientId?: string;
  readonly onAuthenticated?: (redirectPath: string, sessionId: string) => void;
}

type AuthPhase = 'idle' | 'verifying' | 'bind_confirmation';

const UNBOUND_IDENTITY_CODES = new Set([
  'GOOGLE_SUBJECT_NOT_BOUND',
  'GOOGLE_IDENTITY_NOT_BOUND',
  'FIRST_LOGIN_BIND_REQUIRED'
]);

const REASON_MESSAGES: Record<string, { title: string; body: string }> = {
  session_expired: {
    title: 'Session expired',
    body: 'For your security, your session ended. Sign in again to continue where you left off.'
  },
  signed_out: {
    title: 'Signed out',
    body: 'You have been signed out of EduQuest.'
  }
};

export function GoogleLoginCard({
  returnTo,
  reason,
  googleClientId = process.env.NEXT_PUBLIC_GOOGLE_CLIENT_ID ?? '',
  onAuthenticated
}: GoogleLoginCardProps) {
  const [phase, setPhase] = useState<AuthPhase>('idle');
  const [explicitFirstTimeMode, setExplicitFirstTimeMode] = useState(false);
  const [pendingIdToken, setPendingIdToken] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [localError, setLocalError] = useState<string | null>(
    googleClientId ? null : 'Google Sign-In is not configured for this environment.'
  );

  // Strictly development-only local QA override (never enabled in production builds).
  const allowDevManualPaste =
    process.env.NODE_ENV === 'development' &&
    process.env.NEXT_PUBLIC_ENABLE_DEV_OIDC_PASTE === 'true';
  const [devToken, setDevToken] = useState('');
  const [devFieldError, setDevFieldError] = useState<string | null>(null);

  const safeRedirect = sanitizeReturnToPath(returnTo);
  const reasonBanner = reason ? REASON_MESSAGES[reason] ?? null : null;

  const completeNavigation = useCallback(
    (sessionId: string) => {
      if (onAuthenticated) {
        onAuthenticated(safeRedirect, sessionId);
      } else if (typeof window !== 'undefined') {
        window.location.assign(safeRedirect);
      }
    },
    [onAuthenticated, safeRedirect]
  );

  const exchangeGoogleToken = useCallback(
    async (idToken: string, mode: 'login' | 'bind') => {
      setApiError(null);
      setLocalError(null);
      setPhase('verifying');

      try {
        const session =
          mode === 'bind'
            ? await bindFirstLoginGoogleIdentity(idToken)
            : await completeGoogleLogin(idToken);
        setPendingIdToken(null);
        completeNavigation(session.sessionId);
      } catch (err) {
        if (err instanceof ApiClientError) {
          const code = String(err.translated?.errorCode ?? '').toUpperCase();
          if (mode === 'login' && UNBOUND_IDENTITY_CODES.has(code)) {
            setPendingIdToken(idToken);
            setPhase('bind_confirmation');
            return;
          }
          setApiError(err.translated);
        } else {
          setLocalError('Unable to reach the authentication service. Check your connection and try again.');
        }
        setPhase('idle');
      }
    },
    [completeNavigation]
  );

  const handleGoogleCredential = useCallback(
    (response: GoogleCredentialResponse) => {
      const credential = response.credential?.trim();
      if (!credential) {
        setLocalError('Google did not return a valid identity credential. Please try again.');
        return;
      }
      if (explicitFirstTimeMode) {
        setPendingIdToken(credential);
        setApiError(null);
        setLocalError(null);
        setPhase('bind_confirmation');
        return;
      }
      void exchangeGoogleToken(credential, 'login');
    },
    [exchangeGoogleToken, explicitFirstTimeMode]
  );

  const { containerRef, gisState, setGisState, renderGoogleButton } = useGoogleIdentityButton({
    googleClientId,
    active: phase === 'idle',
    explicitFirstTimeMode,
    onCredential: handleGoogleCredential,
    onError: setLocalError
  });

  useEffect(() => {
    if (!pendingIdToken) return;
    const timer = window.setTimeout(() => {
      setPendingIdToken(null);
      setPhase('idle');
      setLocalError('Your Google confirmation timed out. Please sign in again.');
    }, 120_000);
    return () => window.clearTimeout(timer);
  }, [pendingIdToken]);

  const handleDevSubmit = async (e: FormEvent) => {
    e.preventDefault();
    const trimmed = devToken.trim();
    if (trimmed.length < 10) {
      setDevFieldError('Provide a valid Google Workspace OIDC ID token.');
      return;
    }
    setDevFieldError(null);
    await exchangeGoogleToken(trimmed, explicitFirstTimeMode ? 'bind' : 'login');
  };

  return (
    <section
      aria-labelledby="main-heading"
      style={{
        background: 'var(--surface-card)',
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.875rem',
        padding: '1.75rem',
        inlineSize: '100%'
      }}
    >
      {googleClientId ? (
        <Script
          src="https://accounts.google.com/gsi/client"
          strategy="afterInteractive"
          onLoad={renderGoogleButton}
          onError={() => {
            setGisState('error');
            setLocalError(
              'Google Sign-In could not be loaded. Allow accounts.google.com in your browser and refresh.'
            );
          }}
        />
      ) : null}

      {reasonBanner && !apiError && !localError && phase === 'idle' ? (
        <AlertBanner tone="info" title={reasonBanner.title}>
          {reasonBanner.body}
        </AlertBanner>
      ) : null}

      <UnderstandableErrorSummary error={apiError} />
      {localError ? <AlertBanner tone="danger" title={localError} /> : null}

      {phase === 'verifying' ? (
        <div role="status" aria-live="polite" style={{ padding: '1.5rem 0.5rem', textAlign: 'center' }}>
          <p style={{ margin: 0, fontWeight: 600 }}>Verifying your workspace access…</p>
          <p style={{ margin: '0.375rem 0 0', fontSize: '0.875rem', color: 'var(--text-muted)' }}>
            Confirming your organization profile and starting a secure session.
          </p>
        </div>
      ) : null}

      {phase === 'bind_confirmation' && pendingIdToken ? (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <div>
            <h2 style={{ margin: '0 0 0.375rem', fontSize: '1.05rem' }}>Link your Google Workspace account</h2>
            <p style={{ margin: 0, fontSize: '0.875rem', color: 'var(--text-muted)' }}>
              Confirm binding this verified Google Workspace account to your active EduQuest profile.
            </p>
          </div>
          <Button
            type="button"
            variant="primary"
            style={{ inlineSize: '100%' }}
            onClick={() => void exchangeGoogleToken(pendingIdToken, 'bind')}
          >
            Confirm &amp; Link Account
          </Button>
          <Button
            type="button"
            style={{ inlineSize: '100%' }}
            onClick={() => {
              setPendingIdToken(null);
              setExplicitFirstTimeMode(false);
              setApiError(null);
              setLocalError(null);
              setPhase('idle');
            }}
          >
            Use a different Google account
          </Button>
        </div>
      ) : null}

      {phase === 'idle' ? (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <div style={{ minBlockSize: '44px', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
            {gisState === 'loading' ? (
              <div aria-busy="true" aria-label="Loading Google Sign-In" style={{ color: 'var(--text-muted)' }}>
                Loading Google Sign-In…
              </div>
            ) : null}
            <div
              ref={containerRef}
              style={{ inlineSize: '100%', display: gisState === 'ready' ? 'flex' : 'none', justifyContent: 'center' }}
            />
            {gisState === 'error' && googleClientId ? (
              <Button type="button" style={{ inlineSize: '100%' }} onClick={() => window.location.reload()}>
                Retry Google Sign-In
              </Button>
            ) : null}
          </div>
          <div style={{ textAlign: 'center' }}>
            <button
              type="button"
              onClick={() => {
                setApiError(null);
                setLocalError(null);
                setExplicitFirstTimeMode((prev) => !prev);
              }}
              style={{
                background: 'none',
                border: 0,
                padding: '0.25rem',
                color: 'var(--text-muted)',
                fontSize: '0.8125rem',
                textDecoration: 'underline',
                cursor: 'pointer'
              }}
            >
              {explicitFirstTimeMode
                ? 'Back to standard sign-in'
                : 'First time signing in? Link your Google Workspace account'}
            </button>
          </div>
        </div>
      ) : null}

      {allowDevManualPaste ? (
        <details style={{ marginBlockStart: '1.25rem', fontSize: '0.8125rem' }}>
          <summary style={{ cursor: 'pointer', color: 'var(--text-muted)' }}>
            Developer QA: Manual OIDC ID Token
          </summary>
          <form onSubmit={handleDevSubmit} method="POST" noValidate style={{ marginBlockStart: '0.75rem' }}>
            <AccessibleField id="dev-google-oidc-token" label="OIDC ID Token (Dev Only)" error={devFieldError} required>
              {(ariaProps) => (
                <Input
                  {...ariaProps}
                  name="idToken"
                  type="password"
                  autoComplete="off"
                  disableAutocorrect
                  value={devToken}
                  onChange={(e) => {
                    setDevToken(e.target.value);
                    if (devFieldError) setDevFieldError(null);
                  }}
                  required
                />
              )}
            </AccessibleField>
            <Button type="submit" disabled={phase === 'verifying'} style={{ inlineSize: '100%' }}>
              Submit Dev Token
            </Button>
          </form>
        </details>
      ) : null}
    </section>
  );
}
