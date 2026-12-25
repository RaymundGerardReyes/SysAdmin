'use client';

import { Button } from '@/components/ui/button';

export interface CredentialSecretCardProps {
  readonly accountIdentifier: string;
  readonly revealedSecret: string;
  readonly isPasswordVisible: boolean;
  readonly copyStatus: string | null;
  readonly onToggleVisibility: () => void;
  readonly onCopy: () => void;
  readonly onClearNow: () => void;
}

export function CredentialSecretCard({
  accountIdentifier,
  revealedSecret,
  isPasswordVisible,
  copyStatus,
  onToggleVisibility,
  onCopy,
  onClearNow
}: CredentialSecretCardProps) {
  return (
    <section
      aria-label="Protected credential value"
      style={{
        display: 'grid',
        gap: '0.75rem',
        padding: '1rem',
        borderRadius: '0.5rem',
        border: '1px solid var(--border-subtle, #cbd5e1)',
        backgroundColor: 'var(--surface-elevated, #ffffff)'
      }}
    >
      <div>
        <div style={{ fontSize: '0.8125rem', fontWeight: 600, color: 'var(--text-muted)' }}>
          Username / Login Identifier
        </div>
        <code data-testid="revealed-account-identifier">{accountIdentifier}</code>
      </div>

      <div>
        <label
          htmlFor="revealed-credential-secret"
          style={{ display: 'block', fontSize: '0.8125rem', fontWeight: 600, color: 'var(--text-muted)' }}
        >
          Authorized Credential (Masked by Default)
        </label>
        <input
          id="revealed-credential-secret"
          data-testid="revealed-secret-input"
          type={isPasswordVisible ? 'text' : 'password'}
          readOnly
          value={revealedSecret}
          autoComplete="off"
          spellCheck={false}
          style={{
            width: '100%',
            marginBlockStart: '0.25rem',
            padding: '0.5rem 0.625rem',
            fontFamily: 'monospace',
            borderRadius: '0.375rem',
            border: '1px solid var(--border-subtle, #cbd5e1)'
          }}
        />
      </div>

      <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', alignItems: 'center' }}>
        <Button type="button" onClick={onToggleVisibility}>
          {isPasswordVisible ? 'Hide Password' : 'Show Password'}
        </Button>
        <Button type="button" onClick={onCopy}>
          Copy Password
        </Button>
        <Button type="button" onClick={onClearNow}>
          Clear from Screen
        </Button>
        {copyStatus ? (
          <span role="status" style={{ fontSize: '0.8125rem', color: 'var(--text-muted)' }}>
            {copyStatus}
          </span>
        ) : null}
      </div>
    </section>
  );
}
