'use client';

import { useCallback, useEffect, useState } from 'react';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import {
  getCredentialReleaseStatus,
  redeemCredentialRelease,
  type CredentialReleaseStatusDto
} from '../api/credential-releases.client';
import { CredentialReleaseStatus } from './credential-release-status';
import { CredentialSecretCard } from './credential-secret-card';

export interface CredentialRevealPanelProps {
  readonly releaseId: string;
  readonly autoClearMs?: number;
}

const DEFAULT_AUTO_CLEAR_MS = 60_000;

export function CredentialRevealPanel({
  releaseId,
  autoClearMs = DEFAULT_AUTO_CLEAR_MS
}: CredentialRevealPanelProps) {
  const [release, setRelease] = useState<CredentialReleaseStatusDto | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [isRedeeming, setIsRedeeming] = useState(false);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  // Revealed secret lives strictly in component memory — never written to browser persistence.
  const [revealedSecret, setRevealedSecret] = useState<string | null>(null);
  const [isPasswordVisible, setIsPasswordVisible] = useState(false);
  const [clearedNotice, setClearedNotice] = useState<string | null>(null);
  const [copyStatus, setCopyStatus] = useState<string | null>(null);

  const loadRelease = useCallback(async () => {
    setIsLoading(true);
    setApiError(null);
    try {
      const data = await getCredentialReleaseStatus(releaseId);
      setRelease(data);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : ({
              errorCode: 'RELEASE_LOAD_FAILED',
              summary: 'Unable to load credential release details.',
              actionableGuidance: 'Ensure you are signed in with your corporate account and retry.',
              correlationId: 'client-local'
            } as TranslatedUiError)
      );
    } finally {
      setIsLoading(false);
    }
  }, [releaseId]);

  useEffect(() => {
    void loadRelease();
  }, [loadRelease]);

  useEffect(() => {
    if (!revealedSecret) return;
    const timer = setTimeout(() => {
      setRevealedSecret(null);
      setIsPasswordVisible(false);
      setClearedNotice('Credential was automatically cleared from screen memory for your security.');
    }, autoClearMs);

    return () => clearTimeout(timer);
  }, [revealedSecret, autoClearMs]);

  useEffect(() => {
    return () => {
      setRevealedSecret(null);
      setIsPasswordVisible(false);
    };
  }, []);

  const handleRedeem = async () => {
    if (isRedeeming) return;
    setIsRedeeming(true);
    setApiError(null);
    setClearedNotice(null);
    setCopyStatus(null);

    try {
      const redeemed = await redeemCredentialRelease(releaseId);
      setRevealedSecret(redeemed.secretValue);
      setIsPasswordVisible(false);
      setRelease((prev) =>
        prev
          ? {
              ...prev,
              lifecycleStatus: 'Consumed',
              consumedAtUtc: redeemed.consumedAtUtc,
              canCurrentActorRedeem: false
            }
          : prev
      );
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : ({
              errorCode: 'CREDENTIAL_REDEEM_FAILED',
              summary: 'Unable to redeem this one-time credential release.',
              actionableGuidance: 'Refresh status or contact IT Operations if the release expired.',
              correlationId: 'client-local'
            } as TranslatedUiError)
      );
    } finally {
      setIsRedeeming(false);
    }
  };

  const handleCopy = async () => {
    if (!revealedSecret) return;
    try {
      await navigator.clipboard.writeText(revealedSecret);
      setCopyStatus('Copied to clipboard.');
    } catch {
      setCopyStatus('Clipboard copy unavailable; reveal and copy manually.');
    }
  };

  const handleClearNow = () => {
    setRevealedSecret(null);
    setIsPasswordVisible(false);
    setCopyStatus(null);
    setClearedNotice('Credential cleared from screen memory.');
  };

  return (
    <div style={{ display: 'grid', gap: '1rem', maxWidth: '52rem' }}>
      <AlertBanner tone="info" title="Recipient-Bound One-Time Credential Portal">
        Passwords are never transmitted through Google Chat. Redemption requires your active EduQuest
        session and can only be executed once before expiration.
      </AlertBanner>

      <UnderstandableErrorSummary error={apiError} />

      {isLoading ? (
        <p role="status">Loading credential release details...</p>
      ) : release ? (
        <>
          <CredentialReleaseStatus release={release} />

          {revealedSecret ? (
            <CredentialSecretCard
              accountIdentifier={release.accountIdentifier}
              revealedSecret={revealedSecret}
              isPasswordVisible={isPasswordVisible}
              copyStatus={copyStatus}
              onToggleVisibility={() => setIsPasswordVisible((prev) => !prev)}
              onCopy={() => void handleCopy()}
              onClearNow={handleClearNow}
            />
          ) : null}

          {clearedNotice ? (
            <p role="status" data-testid="secret-cleared-notice" style={{ margin: 0, fontSize: '0.875rem', color: 'var(--text-muted)' }}>
              {clearedNotice}
            </p>
          ) : null}

          {!revealedSecret ? (
            <div style={{ display: 'flex', gap: '0.75rem', alignItems: 'center', flexWrap: 'wrap' }}>
              {release.canCurrentActorRedeem ? (
                <Button type="button" variant="primary" disabled={isRedeeming} onClick={handleRedeem}>
                  {isRedeeming ? 'Redeeming...' : 'Redeem One-Time Credential'}
                </Button>
              ) : (
                <p data-testid="cannot-redeem-reason" style={{ margin: 0, fontSize: '0.875rem', color: 'var(--text-muted)' }}>
                  {release.lifecycleStatus === 'Consumed'
                    ? 'This one-time credential release has already been redeemed.'
                    : release.lifecycleStatus === 'Revoked'
                      ? 'This credential release has been revoked and cannot be redeemed.'
                      : release.lifecycleStatus === 'Expired'
                        ? 'This credential release has expired. Request a new release from an administrator.'
                        : 'Only the assigned active recipient employee can redeem this credential release.'}
                </p>
              )}
              <Button type="button" onClick={() => void loadRelease()} disabled={isLoading || isRedeeming}>
                Refresh Status
              </Button>
            </div>
          ) : null}
        </>
      ) : null}
    </div>
  );
}
