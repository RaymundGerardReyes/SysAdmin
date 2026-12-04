'use client';

import { useCallback, useEffect, useState, type FormEvent } from 'react';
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
} from './use-google-identity-button';

export type AuthPhase = 'idle' | 'verifying' | 'bind_confirmation';

const UNBOUND_IDENTITY_CODES = new Set([
  'GOOGLE_SUBJECT_NOT_BOUND',
  'GOOGLE_IDENTITY_NOT_BOUND',
  'FIRST_LOGIN_BIND_REQUIRED'
]);

export interface UseGoogleLoginFlowArgs {
  readonly returnTo?: string | null;
  readonly googleClientId: string;
  readonly onAuthenticated?: (redirectPath: string, sessionId: string) => void;
}

export function useGoogleLoginFlow({
  returnTo,
  googleClientId,
  onAuthenticated
}: UseGoogleLoginFlowArgs) {
  const [phase, setPhase] = useState<AuthPhase>('idle');
  const [explicitFirstTimeMode, setExplicitFirstTimeMode] = useState(false);
  const [pendingIdToken, setPendingIdToken] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [localError, setLocalError] = useState<string | null>(
    googleClientId ? null : 'Google Sign-In is not configured for this environment.'
  );
  const [devToken, setDevToken] = useState('');
  const [devFieldError, setDevFieldError] = useState<string | null>(null);

  const safeRedirect = sanitizeReturnToPath(returnTo);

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

  const gsi = useGoogleIdentityButton({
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

  return {
    phase,
    setPhase,
    explicitFirstTimeMode,
    setExplicitFirstTimeMode,
    pendingIdToken,
    setPendingIdToken,
    apiError,
    setApiError,
    localError,
    setLocalError,
    devToken,
    setDevToken,
    devFieldError,
    setDevFieldError,
    exchangeGoogleToken,
    handleDevSubmit,
    ...gsi
  };
}
