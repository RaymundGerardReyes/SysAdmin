'use client';

import Script from 'next/script';
import { useEffect, useRef } from 'react';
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
  const bindingHeadingRef = useRef<HTMLHeadingElement>(null);

  useEffect(() => {
    if (flow.phase === 'bind_confirmation') bindingHeadingRef.current?.focus();
  }, [flow.phase]);

  return (
    <div className="grid gap-4">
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
        <p role="status" className="grid min-h-11 place-items-center rounded-lg bg-surface-muted px-3 py-2 text-center text-sm font-medium text-text-primary">
          Verifying your workspace access…
        </p>
      ) : null}

      {flow.phase === 'bind_confirmation' && flow.pendingIdToken ? (
        <div className="grid gap-3">
          <div>
            <h2 ref={bindingHeadingRef} tabIndex={-1} className="mb-1 text-base font-semibold text-text-primary">
              Link your Google Workspace account
            </h2>
            <p className="text-sm leading-relaxed text-text-muted">
              Confirm binding this verified Google Workspace account to your active EduQuest profile.
            </p>
          </div>
          <Button
            type="button"
            variant="primary"
            className="w-full"
            onClick={() => void flow.exchangeGoogleToken(flow.pendingIdToken!, 'bind')}
          >
            Confirm &amp; Link Account
          </Button>
          <Button
            type="button"
            className="w-full"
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
        <>
          {googleClientId && flow.gisState !== 'error' ? (
            <div className="grid min-h-11 items-center">
              {flow.gisState === 'loading' ? (
                <p role="status" className="col-start-1 row-start-1 text-center text-sm text-text-muted">
                  Loading Google Sign-In…
                </p>
              ) : null}
              <div
                ref={flow.containerRef}
                className={flow.gisState === 'ready'
                  ? 'col-start-1 row-start-1 flex min-w-0 justify-center'
                  : 'invisible col-start-1 row-start-1 min-w-0'}
              />
            </div>
          ) : null}
          {flow.gisState === 'error' && googleClientId ? (
            <Button type="button" className="w-full" onClick={() => window.location.reload()}>
              Retry Google Sign-In
            </Button>
          ) : null}
          {(googleClientId && flow.gisState !== 'error') || allowDevManualPaste ? (
            <div className="border-t border-border-subtle pt-2 text-center">
              <button
                type="button"
                className="min-h-11 cursor-pointer rounded-md px-2 py-2 text-sm font-medium text-brand-accent underline-offset-4 hover:underline"
                onClick={() => {
                  flow.setApiError(null);
                  flow.setLocalError(null);
                  flow.setExplicitFirstTimeMode((prev) => !prev);
                }}
              >
                {flow.explicitFirstTimeMode
                  ? 'Back to standard sign-in'
                  : 'First time signing in? Link your Google Workspace account'}
              </button>
            </div>
          ) : null}
        </>
      ) : null}

      {allowDevManualPaste ? (
        <details className="border-t border-border-subtle pt-3 text-sm">
          <summary className="cursor-pointer rounded-sm text-text-muted">
            Developer QA: Manual OIDC ID Token
          </summary>
          <form onSubmit={flow.handleDevSubmit} method="POST" noValidate className="mt-3">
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
            <Button type="submit" disabled={flow.phase === 'verifying'} className="w-full">
              Submit Dev Token
            </Button>
          </form>
        </details>
      ) : null}
    </div>
  );
}
