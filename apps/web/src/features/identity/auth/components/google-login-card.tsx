'use client';

import { useState, type FormEvent } from 'react';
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

export interface GoogleLoginCardProps {
  readonly returnTo?: string | null;
  readonly onAuthenticated?: (redirectPath: string, sessionId: string) => void;
}

export function GoogleLoginCard({ returnTo, onAuthenticated }: GoogleLoginCardProps) {
  const [idToken, setIdToken] = useState('');
  const [isFirstTimeBind, setIsFirstTimeBind] = useState(false);
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const safeRedirect = sanitizeReturnToPath(returnTo);

  const validateToken = (value: string): string | null => {
    if (value.trim().length < 10) {
      return 'Provide a valid Google Workspace OIDC ID token assertion.';
    }
    return null;
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setApiError(null);
    const validationMsg = validateToken(idToken);
    if (validationMsg) {
      setFieldError(validationMsg);
      return;
    }

    setIsSubmitting(true);
    try {
      const session = isFirstTimeBind
        ? await bindFirstLoginGoogleIdentity(idToken.trim())
        : await completeGoogleLogin(idToken.trim());

      if (onAuthenticated) {
        onAuthenticated(safeRedirect, session.sessionId);
      } else if (typeof window !== 'undefined') {
        window.location.assign(safeRedirect);
      }
    } catch (err) {
      if (err instanceof ApiClientError) {
        setApiError(err.translated);
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <section
      style={{
        background: 'var(--surface-card)',
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.75rem',
        padding: '1.75rem',
        maxInlineSize: '30rem',
        margin: '0 auto'
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit} method="POST" noValidate>
        <AccessibleField
          id="google-oidc-token"
          label="Google Workspace OIDC Assertion"
          hint="Verified server-side against EffectiveLogin = Enabled AND GoogleBound AND RegistryDesiredEnabled AND ActiveEmployee."
          error={fieldError}
          required
        >
          {(ariaProps) => (
            <Input
              {...ariaProps}
              name="idToken"
              type="password"
              autoComplete="one-time-code"
              disableAutocorrect
              value={idToken}
              onBlur={() => {
                if (idToken.length > 0) setFieldError(validateToken(idToken));
              }}
              onChange={(e) => {
                setIdToken(e.target.value);
                if (fieldError) setFieldError(null);
              }}
              required
            />
          )}
        </AccessibleField>

        <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem', marginBlockEnd: '1.25rem' }}>
          <input
            id="first-login-bind"
            name="firstLoginBind"
            type="checkbox"
            checked={isFirstTimeBind}
            onChange={(e) => setIsFirstTimeBind(e.target.checked)}
          />
          <label htmlFor="first-login-bind">First-time Google Workspace subject bind</label>
        </div>

        <Button type="submit" variant="primary" disabled={isSubmitting} style={{ inlineSize: '100%' }}>
          {isSubmitting ? 'Verifying Zero-Trust Session…' : 'Sign in with Google Workspace'}
        </Button>
      </form>
    </section>
  );
}
