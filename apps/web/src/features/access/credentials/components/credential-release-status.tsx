'use client';

import type { CredentialReleaseStatusDto } from '../api/credential-releases.client';

export interface CredentialReleaseStatusProps {
  readonly release: CredentialReleaseStatusDto;
}

function formatUtcTimestamp(iso: string | null | undefined): string {
  if (!iso) return '—';
  const parsed = new Date(iso);
  if (Number.isNaN(parsed.getTime())) return iso;
  return parsed.toISOString().replace('T', ' ').replace(/\.\d{3}Z$/, ' UTC');
}

export function CredentialReleaseStatus({ release }: CredentialReleaseStatusProps) {
  const chat = release.latestChatDelivery;

  return (
    <section
      aria-label="Credential release metadata"
      style={{
        display: 'grid',
        gap: '0.75rem',
        padding: '1rem',
        borderRadius: '0.5rem',
        border: '1px solid var(--border-subtle, #cbd5e1)',
        backgroundColor: 'var(--surface-elevated, #ffffff)'
      }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
        <div>
          <h2 style={{ margin: 0, fontSize: '1.125rem' }}>{release.serviceName}</h2>
          <p style={{ margin: '0.25rem 0 0', fontSize: '0.875rem', color: 'var(--text-muted)' }}>
            {release.serviceAccountDisplayLabel} ({release.accountIdentifier})
          </p>
        </div>
        <span
          role="status"
          data-testid="release-lifecycle-status"
          style={{
            padding: '0.25rem 0.625rem',
            borderRadius: '9999px',
            fontSize: '0.8125rem',
            fontWeight: 600,
            border: '1px solid var(--border-subtle, #cbd5e1)'
          }}
        >
          Status: {release.lifecycleStatus}
        </span>
      </div>

      <dl
        style={{
          display: 'grid',
          gridTemplateColumns: 'repeat(auto-fit, minmax(220px, 1fr))',
          gap: '0.75rem',
          margin: 0,
          fontSize: '0.875rem'
        }}
      >
        <div>
          <dt style={{ color: 'var(--text-muted)', fontWeight: 600 }}>Employee</dt>
          <dd style={{ margin: '0.125rem 0 0' }}>
            {release.recipientEmployeeFullName} ({release.recipientEmployeeBusinessId})
          </dd>
        </div>

        <div>
          <dt style={{ color: 'var(--text-muted)', fontWeight: 600 }}>System Account &amp; Identifier</dt>
          <dd style={{ margin: '0.125rem 0 0' }}>
            <code>{release.accountIdentifier}</code> ({release.accessRole})
          </dd>
        </div>

        <div>
          <dt style={{ color: 'var(--text-muted)', fontWeight: 600 }}>Credential Availability</dt>
          <dd style={{ margin: '0.125rem 0 0' }}>
            {release.hasCredentialVaultRef
              ? release.isSharedAccount
                ? 'Vault-Backed (Shared Account)'
                : 'Vault-Backed (Individual Account)'
              : 'SSO-Federated (No Vault Secret)'}
          </dd>
        </div>

        <div>
          <dt style={{ color: 'var(--text-muted)', fontWeight: 600 }}>Release Expiration</dt>
          <dd style={{ margin: '0.125rem 0 0' }}>{formatUtcTimestamp(release.expiresAtUtc)}</dd>
        </div>

        <div>
          <dt style={{ color: 'var(--text-muted)', fontWeight: 600 }}>Redemption Status</dt>
          <dd style={{ margin: '0.125rem 0 0' }}>
            {release.consumedAtUtc
              ? `Redeemed at ${formatUtcTimestamp(release.consumedAtUtc)}`
              : release.revokedAtUtc
                ? `Revoked at ${formatUtcTimestamp(release.revokedAtUtc)}`
                : release.lifecycleStatus === 'Expired'
                  ? 'Expired before redemption'
                  : 'Pending one-time redemption'}
          </dd>
        </div>

        <div>
          <dt style={{ color: 'var(--text-muted)', fontWeight: 600 }}>Google Chat Notification</dt>
          <dd
            style={{
              margin: '0.125rem 0 0',
              fontWeight: 600,
              color:
                chat?.status === 'Delivered'
                  ? 'var(--status-success, #15803d)'
                  : chat?.status === 'Failed'
                    ? 'var(--status-danger, #b91c1c)'
                    : 'var(--status-warning, #b45309)'
            }}
            data-testid="chat-delivery-status"
          >
            {chat
              ? `${chat.status} (Attempt #${chat.attemptNumber})${chat.errorCode ? ` — ${chat.errorCode}` : ''}`
              : 'Queued / Checking Google Chat delivery...'}
          </dd>
        </div>
      </dl>

      {chat?.safeErrorMessage ? (
        <p
          role={chat.status === 'Failed' ? 'alert' : 'status'}
          style={{
            margin: 0,
            padding: '0.5rem 0.625rem',
            borderRadius: '0.375rem',
            fontSize: '0.8125rem',
            border: '1px solid var(--border-subtle, #cbd5e1)',
            backgroundColor: 'var(--surface-muted, #f8fafc)',
            color: chat.status === 'Failed' ? 'var(--status-danger, #b91c1c)' : 'var(--text-primary)'
          }}
        >
          Delivery note: {chat.safeErrorMessage}
        </p>
      ) : null}

      {release.revocationReason ? (
        <p style={{ margin: 0, fontSize: '0.8125rem', color: 'var(--status-danger)' }}>
          Revocation reason: {release.revocationReason}
        </p>
      ) : null}
    </section>
  );
}
