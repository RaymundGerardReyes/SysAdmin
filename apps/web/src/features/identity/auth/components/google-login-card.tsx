'use client';

import Script from 'next/script';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { useGoogleLoginFlow } from '../hooks/use-google-login-flow';

export interface GoogleLoginCardProps {
  readonly returnTo?: string | null;
  readonly reason?: string | null;
  readonly googleClientId?: string;
  readonly onAuthenticated?: (redirectPath: string, sessionId: string) => void;
}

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
  const flow = useGoogleLoginFlow({ returnTo, googleClientId, onAuthenticated });

  const allowDevManualPaste =
    process.env.NODE_ENV === 'development' &&
    process.env.NEXT_PUBLIC_ENABLE_DEV_OIDC_PASTE === 'true';
  const reasonBanner = reason ? REASON_MESSAGES[reason] ?? null : null;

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
          onLoad={flow.renderGoogleButton}
          onError={() => {
            flow.setGisState('error');
            flow.setLocalError(
              'Google Sign-In could not be loaded. Allow accounts.google.com in your browser and refresh.'
            );
          }}
        />
      ) : null}

      {reasonBanner && !flow.apiError && !flow.localError && flow.phase === 'idle' ? (
        <AlertBanner tone="info" title={reasonBanner.title}>
          {reasonBanner.body}
        </AlertBanner>
      ) : null}

      <UnderstandableErrorSummary error={flow.apiError} />
      {flow.localError ? <AlertBanner tone="danger" title={flow.localError} /> : null}

      {flow.phase === 'verifying' ? (
        <div role="status" aria-live="polite" style={{ padding: '1.5rem 0.5rem', textAlign: 'center' }}>
          <p style={{ margin: 0, fontWeight: 600 }}>Verifying your workspace access…</p>
          <p style={{ margin: '0.375rem 0 0', fontSize: '0.875rem', color: 'var(--text-muted)' }}>
            Confirming your organization profile and starting a secure session.
          </p>
        </div>
      ) : null}

      {flow.phase === 'bind_confirmation' && flow.pendingIdToken ? (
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
            onClick={() => void flow.exchangeGoogleToken(flow.pendingIdToken!, 'bind')}
          >
            Confirm &amp; Link Account
          </Button>
          <Button
            type="button"
            style={{ inlineSize: '100%' }}
            onClick={() => {
              flow.setPendingIdToken(null);
              flow.setExplicitFirstTimeMode(false);
              flow.setApiError(null);
              flow.setLocalError(null);
              flow.setPhase('idle');
            }}
          >
            Use a different Google account
          </Button>
        </div>
      ) : null}

      {flow.phase === 'idle' ? (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <div style={{ minBlockSize: '44px', display: 'flex', alignItems: 'center', justifyContent: 'center' }}>
            {flow.gisState === 'loading' ? (
              <div aria-busy="true" aria-label="Loading Google Sign-In" style={{ color: 'var(--text-muted)' }}>
                Loading Google Sign-In…
              </div>
            ) : null}
            <div
              ref={flow.containerRef}
              style={{ inlineSize: '100%', display: flow.gisState === 'ready' ? 'flex' : 'none', justifyContent: 'center' }}
            />
            {flow.gisState === 'error' && googleClientId ? (
              <Button type="button" style={{ inlineSize: '100%' }} onClick={() => window.location.reload()}>
                Retry Google Sign-In
              </Button>
            ) : null}
          </div>
          <div style={{ textAlign: 'center' }}>
            <button
              type="button"
              onClick={() => {
                flow.setApiError(null);
                flow.setLocalError(null);
                flow.setExplicitFirstTimeMode((prev) => !prev);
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
              {flow.explicitFirstTimeMode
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
          <form onSubmit={flow.handleDevSubmit} method="POST" noValidate style={{ marginBlockStart: '0.75rem' }}>
            <AccessibleField id="dev-google-oidc-token" label="OIDC ID Token (Dev Only)" error={flow.devFieldError} required>
              {(ariaProps) => (
                <Input
                  {...ariaProps}
                  name="idToken"
                  type="password"
                  autoComplete="off"
                  disableAutocorrect
                  value={flow.devToken}
                  onChange={(e) => {
                    flow.setDevToken(e.target.value);
                    if (flow.devFieldError) flow.setDevFieldError(null);
                  }}
                  required
                />
              )}
            </AccessibleField>
            <Button type="submit" disabled={flow.phase === 'verifying'} style={{ inlineSize: '100%' }}>
              Submit Dev Token
            </Button>
          </form>
        </details>
      ) : null}
    </section>
  );
}
