'use client';

import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import Script from 'next/script';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import {
  bindFirstLoginGoogleIdentity,
  completeGoogleLogin,
  sanitizeReturnToPath
} from '../api/auth.client';

interface GoogleCredentialResponse {
  credential?: string;
  select_by?: string;
}

interface GoogleAccountsIdApi {
  initialize: (config: {
    client_id: string;
    callback: (response: GoogleCredentialResponse) => void;
    auto_select?: boolean;
    cancel_on_tap_outside?: boolean;
    ux_mode?: 'popup' | 'redirect';
  }) => void;
  renderButton: (
    parent: HTMLElement,
    options: {
      theme?: 'outline' | 'filled_blue' | 'filled_black';
      size?: 'large' | 'medium' | 'small';
      text?: 'signin_with' | 'signup_with' | 'continue_with' | 'signin';
      shape?: 'rectangular' | 'pill' | 'circle' | 'square';
      logo_alignment?: 'left' | 'center';
      width?: number;
    }
  ) => void;
  cancel: () => void;
}

declare global {
  interface Window {
    google?: {
      accounts?: {
        id?: GoogleAccountsIdApi;
      };
    };
  }
}

export interface GoogleLoginCardProps {
  readonly returnTo?: string | null;
  readonly reason?: string | null;
  readonly googleClientId?: string;
  readonly onAuthenticated?: (redirectPath: string, sessionId: string) => void;
}

type AuthPhase = 'idle' | 'verifying' | 'bind_confirmation';
type GisLoadState = 'loading' | 'ready' | 'error';

// Confirm exact backend error code(s) for unbound first-time Google identities in error-translator.ts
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

function isUnboundIdentityError(err: ApiClientError): boolean {
  const code = String(err.translated?.errorCode ?? "").toUpperCase();
  return UNBOUND_IDENTITY_CODES.has(code);
}

export function GoogleLoginCard({
  returnTo,
  reason,
  googleClientId = process.env.NEXT_PUBLIC_GOOGLE_CLIENT_ID ?? '',
  onAuthenticated
}: GoogleLoginCardProps) {
  const [phase, setPhase] = useState<AuthPhase>('idle');
  const [gisState, setGisState] = useState<GisLoadState>(
    googleClientId ? 'loading' : 'error'
  );
  const [explicitFirstTimeMode, setExplicitFirstTimeMode] = useState(false);
  const [pendingIdToken, setPendingIdToken] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [localError, setLocalError] = useState<string | null>(
    googleClientId ? null : 'Google Sign-In is not configured for this environment.'
  );

  // Strictly dev-only local QA override
  const allowDevManualPaste =
    process.env.NODE_ENV === 'development' &&
    process.env.NEXT_PUBLIC_ENABLE_DEV_OIDC_PASTE === 'true';
  const [devToken, setDevToken] = useState('');
  const [devFieldError, setDevFieldError] = useState<string | null>(null);

  const googleBtnContainerRef = useRef<HTMLDivElement | null>(null);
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
          // Seamless first-time bind detection: transition to explicit confirmation instead of dead-ending
          if (mode === 'login' && isUnboundIdentityError(err)) {
            setPendingIdToken(idToken);
            setPhase('bind_confirmation');
            return;
          }
          setApiError(err.translated);
        } else {
          setLocalError(
            'Unable to reach the authentication service. Check your connection and try again.'
          );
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

  const renderGoogleButton = useCallback(() => {
    const gis = window.google?.accounts?.id;
    const container = googleBtnContainerRef.current;

    if (!googleClientId || !gis || !container) {
      return;
    }

    gis.initialize({
      client_id: googleClientId,
      callback: handleGoogleCredential,
      auto_select: false,
      cancel_on_tap_outside: true,
      ux_mode: 'popup'
    });

    container.innerHTML = '';
    const containerWidth = Math.min(Math.max(container.offsetWidth || 352, 240), 400);
    gis.renderButton(container, {
      theme: 'outline',
      size: 'large',
      text: explicitFirstTimeMode ? 'signin_with' : 'continue_with',
      shape: 'rectangular',
      logo_alignment: 'left',
      width: containerWidth
    });

    setGisState('ready');
  }, [explicitFirstTimeMode, googleClientId, handleGoogleCredential]);

  // Re-render GIS button when returning to idle, when cached in window, or as soon as GSI finishes initializing
  useEffect(() => {
    if (phase !== 'idle' || !googleClientId) {
      return;
    }

    if (window.google?.accounts?.id && googleBtnContainerRef.current) {
      renderGoogleButton();
      return;
    }

    let attempts = 0;
    const maxAttempts = 40; // 40 * 200ms = 8s timeout
    const intervalId = window.setInterval(() => {
      attempts += 1;
      if (window.google?.accounts?.id && googleBtnContainerRef.current) {
        window.clearInterval(intervalId);
        renderGoogleButton();
        return;
      }

      if (attempts >= maxAttempts) {
        window.clearInterval(intervalId);
        setGisState((prev) => (prev === 'ready' ? prev : 'error'));
        setLocalError(
          'Google Sign-In timed out while loading accounts.google.com. Check your network or content blocker and retry.'
        );
      }
    }, 200);

    return () => window.clearInterval(intervalId);
  }, [phase, googleClientId, renderGoogleButton]);

  // Auto-expire in-memory pending bind token after 2 minutes for security hygiene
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
              'Google Sign-In could not be loaded. Allow accounts.google.com in your browser or content blocker and refresh.'
            );
          }}
        />
      ) : null}

      {/* Contextual Session Notice (only when no active error is shown) */}
      {reasonBanner && !apiError && !localError && phase === 'idle' ? (
        <div
          role="status"
          style={{
            padding: '0.75rem 0.875rem',
            marginBlockEnd: '1.25rem',
            borderRadius: '0.5rem',
            border: '1px solid var(--border-subtle)',
            fontSize: '0.875rem'
          }}
        >
          <strong style={{ display: 'block', marginBlockEnd: '0.2rem' }}>
            {reasonBanner.title}
          </strong>
          <span style={{ color: 'var(--text-muted)' }}>{reasonBanner.body}</span>
        </div>
      ) : null}

      {/* Backend Translated Errors */}
      <UnderstandableErrorSummary error={apiError} />

      {/* Local / Network / GIS Fallback Errors */}
      {localError ? (
        <div
          role="alert"
          aria-live="assertive"
          style={{
            padding: '0.75rem 0.875rem',
            marginBlockEnd: '1.25rem',
            borderRadius: '0.5rem',
            border: '1px solid var(--border-danger, #dc2626)',
            color: 'var(--text-danger, #b91c1c)',
            fontSize: '0.875rem'
          }}
        >
          {localError}
        </div>
      ) : null}

      {/* STATE 1: Verifying session with EduQuest backend */}
      {phase === 'verifying' ? (
        <div
          role="status"
          aria-live="polite"
          style={{
            padding: '1.5rem 0.5rem',
            textAlign: 'center',
            display: 'grid',
            gap: '0.5rem'
          }}
        >
          <p style={{ margin: 0, fontWeight: 500 }}>Verifying your workspace access…</p>
          <p style={{ margin: 0, fontSize: '0.875rem', color: 'var(--text-muted)' }}>
            Confirming your organization profile and starting a secure session.
          </p>
        </div>
      ) : null}

      {/* STATE 2: Guided First-Time Identity Binding Confirmation */}
      {phase === 'bind_confirmation' && pendingIdToken ? (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <div>
            <h2 style={{ margin: '0 0 0.375rem', fontSize: '1.05rem', fontWeight: 600 }}>
              Link your Google Workspace account
            </h2>
            <p style={{ margin: 0, fontSize: '0.875rem', color: 'var(--text-muted)' }}>
              Confirm that you want to bind this verified Google Workspace account to your active
              EduQuest employee profile for future sign-ins.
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
            variant="secondary"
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

      {/* STATE 3: Idle Google Sign-In */}
      {phase === 'idle' ? (
        <div style={{ display: 'grid', gap: '1rem' }}>
          {explicitFirstTimeMode ? (
            <div
              style={{
                padding: '0.625rem 0.75rem',
                borderRadius: '0.5rem',
                border: '1px solid var(--border-subtle)',
                fontSize: '0.8125rem',
                color: 'var(--text-muted)'
              }}
            >
              <strong style={{ color: 'inherit' }}>First-time account linking:</strong> Choose your
              work Google account below to verify and link your EduQuest profile.
            </div>
          ) : null}

          <div
            style={{
              minBlockSize: '44px',
              display: 'flex',
              alignItems: 'center',
              justifyContent: 'center'
            }}
          >
            {gisState === 'loading' ? (
              <div
                aria-busy="true"
                aria-label="Loading Google Sign-In"
                style={{
                  inlineSize: '100%',
                  blockSize: '44px',
                  borderRadius: '0.375rem',
                  border: '1px solid var(--border-subtle)',
                  display: 'grid',
                  placeItems: 'center',
                  fontSize: '0.875rem',
                  color: 'var(--text-muted)'
                }}
              >
                Loading Google Sign-In…
              </div>
            ) : null}

            <div
              ref={googleBtnContainerRef}
              style={{
                inlineSize: '100%',
                display: gisState === 'ready' ? 'flex' : 'none',
                justifyContent: 'center'
              }}
            />

            {gisState === 'error' && googleClientId ? (
              <Button
                type="button"
                variant="secondary"
                style={{ inlineSize: '100%' }}
                onClick={() => window.location.reload()}
              >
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

      {/* Governance & Recovery Footer */}
      <footer
        style={{
          marginBlockStart: '1.5rem',
          paddingBlockStart: '1rem',
          borderBlockStart: '1px solid var(--border-subtle)',
          fontSize: '0.8125rem',
          color: 'var(--text-muted)',
          lineHeight: 1.5
        }}
      >
        Access requires an active employee profile in the EduQuest Login Registry. If your work
        account is denied, switch to your organization Google account or contact your workspace
        administrator.
      </footer>

      {/* Strictly Development-Only Manual OIDC Paste Harness */}
      {allowDevManualPaste ? (
        <details style={{ marginBlockStart: '1.25rem', fontSize: '0.8125rem' }}>
          <summary style={{ cursor: 'pointer', color: 'var(--text-muted)' }}>
            Developer QA: Manual OIDC ID Token
          </summary>
          <form onSubmit={handleDevSubmit} method="POST" noValidate style={{ marginBlockStart: '0.75rem' }}>
            <AccessibleField
              id="dev-google-oidc-token"
              label="OIDC ID Token (Dev Only)"
              error={devFieldError}
              required
            >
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
            <Button type="submit" variant="secondary" disabled={phase === 'verifying'} style={{ inlineSize: '100%' }}>
              Submit Dev Token
            </Button>
          </form>
        </details>
      ) : null}
    </section>
  );
}