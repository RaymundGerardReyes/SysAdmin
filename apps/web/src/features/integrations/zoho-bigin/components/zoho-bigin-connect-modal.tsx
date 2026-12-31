'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { connectZohoBigin, getZohoBiginAuthorizeUrl } from '../api/zoho-bigin.client';
import {
  ZOHO_BIGIN_DATA_CENTERS,
  type ZohoBiginDataCenter,
  type ZohoBiginStatus
} from '../api/zoho-bigin.types';

export interface ZohoBiginConnectModalProps {
  readonly open: boolean;
  readonly onClose: () => void;
  readonly defaultDataCenter: ZohoBiginDataCenter;
  readonly requiredScopes: readonly string[];
  readonly oAuthRedirectConfigured: boolean;
  readonly onConnected: (status: ZohoBiginStatus) => void;
}

export function ZohoBiginConnectModal(props: ZohoBiginConnectModalProps) {
  const [dataCenter, setDataCenter] = useState<ZohoBiginDataCenter>(props.defaultDataCenter);
  const [mode, setMode] = useState<'self-client' | 'oauth-redirect'>(
    props.oAuthRedirectConfigured ? 'oauth-redirect' : 'self-client'
  );
  const [grantCode, setGrantCode] = useState('');
  const [copiedScopes, setCopiedScopes] = useState(false);
  const [busy, setBusy] = useState(false);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const scopeCsv = props.requiredScopes.join(',');

  const handleCopyScopes = async () => {
    try {
      await navigator.clipboard.writeText(scopeCsv);
      setCopiedScopes(true);
      setTimeout(() => setCopiedScopes(false), 2000);
    } catch {
      // Clipboard may be unavailable in restricted contexts.
    }
  };

  const handleOAuthRedirect = async () => {
    if (busy) return;
    setBusy(true);
    setApiError(null);
    try {
      const callbackUrl = `${window.location.origin}/reporting/crm-intelligence`;
      const res = await getZohoBiginAuthorizeUrl(dataCenter, callbackUrl);
      sessionStorage.setItem('eq_zbigin_oauth_state', res.state);
      sessionStorage.setItem('eq_zbigin_oauth_dc', dataCenter);
      sessionStorage.setItem('eq_zbigin_oauth_redirect', callbackUrl);
      window.location.assign(res.authorizeUrl);
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Unable to start Zoho OAuth redirect.' }, 500)
      );
      setBusy(false);
    }
  };

  const handleSelfClientSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (busy || !grantCode.trim()) return;
    setBusy(true);
    setApiError(null);
    try {
      const status = await connectZohoBigin({
        dataCenter,
        authorizationCode: grantCode.trim(),
        isSelfClient: true
      });
      setGrantCode('');
      props.onConnected(status);
      props.onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to exchange Zoho Bigin grant code.' }, 500)
      );
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog
      open={props.open}
      onClose={props.onClose}
      title="Connect Zoho Bigin API Gateway (GET-Only .READ)"
      description="Authorize an org-wide Zoho Bigin Administrator token using strictly read-only .READ scopes. Tokens are encrypted at rest with AES-256-GCM."
    >
      <div className="flex max-w-2xl flex-col gap-4">
        <UnderstandableErrorSummary error={apiError} />

        <AlertBanner tone="info" title="Administrator Role Required">
          Authorize using a Zoho Bigin Administrator account at the top of your Role Hierarchy so every rep&apos;s Tasks, Events, Calls, and Notes are visible.
        </AlertBanner>

        <AccessibleField id="zbigin-dc" label="Zoho Bigin Data Center Region" required>
          {(aria) => (
            <Select
              {...aria}
              value={dataCenter}
              onChange={(e) => setDataCenter(e.target.value as ZohoBiginDataCenter)}
              options={ZOHO_BIGIN_DATA_CENTERS.map((d) => ({
                value: d.code,
                label: `${d.label} — ${d.gateway}`
              }))}
            />
          )}
        </AccessibleField>

        <fieldset className="rounded-lg border border-border-subtle bg-surface-canvas p-3">
          <legend className="px-1 text-xs font-bold text-text-primary">Connection Method</legend>
          <div className="flex flex-wrap gap-4 text-xs">
            <label className="inline-flex cursor-pointer items-center gap-1.5 font-semibold">
              <input
                type="radio"
                name="zbigin-auth-mode"
                checked={mode === 'self-client'}
                onChange={() => setMode('self-client')}
                className="accent-[#7A159D]"
              />
              Zoho Self-Client Grant Code (Recommended for localhost / private LAN)
            </label>
            <label className="inline-flex cursor-pointer items-center gap-1.5 font-semibold">
              <input
                type="radio"
                name="zbigin-auth-mode"
                checked={mode === 'oauth-redirect'}
                onChange={() => setMode('oauth-redirect')}
                className="accent-[#7A159D]"
              />
              Standard OAuth 2.0 Browser Redirect
            </label>
          </div>
        </fieldset>

        {mode === 'self-client' ? (
          <form onSubmit={(e) => void handleSelfClientSubmit(e)} className="flex flex-col gap-3">
            <div className="rounded-lg border border-border-subtle bg-surface-muted p-3 text-xs">
              <div className="mb-1 flex items-center justify-between gap-2">
                <span className="font-semibold text-text-primary">Least-Privilege .READ Scopes (paste into Zoho API Console → Self Client)</span>
                <Button type="button" onClick={() => void handleCopyScopes()}>
                  {copiedScopes ? 'Copied!' : 'Copy Scopes'}
                </Button>
              </div>
              <code className="block break-all text-[11px] text-text-muted">{scopeCsv}</code>
            </div>

            <AccessibleField
              id="zbigin-grant-code"
              label="Self-Client Grant Token (expires in 2–10 minutes)"
              required
            >
              {(aria) => (
                <Input
                  {...aria}
                  isCodeOrIdentifier
                  placeholder="1000.xxxxxxxxxxxxxxxxxxxxxxxx.yyyyyyyyyyyy"
                  value={grantCode}
                  onChange={(e) => setGrantCode(e.target.value)}
                />
              )}
            </AccessibleField>

            <div className="flex justify-end gap-2 border-t border-border-subtle pt-3">
              <Button type="button" onClick={props.onClose}>Cancel</Button>
              <Button type="submit" variant="primary" disabled={busy || !grantCode.trim()}>
                {busy ? 'Connecting & Running Pre-Flight...' : 'Connect & Verify Pre-Flight'}
              </Button>
            </div>
          </form>
        ) : (
          <div className="flex flex-col gap-3">
            <p className="m-0 text-xs text-text-muted">
              Redirects to Zoho Accounts for <code>{dataCenter}</code> with <code>access_type=offline&amp;prompt=consent</code> and returns to this workspace automatically.
            </p>
            <div className="flex justify-end gap-2 border-t border-border-subtle pt-3">
              <Button type="button" onClick={props.onClose}>Cancel</Button>
              <Button type="button" variant="primary" disabled={busy} onClick={() => void handleOAuthRedirect()}>
                {busy ? 'Redirecting to Zoho...' : 'Authorize with Zoho Bigin →'}
              </Button>
            </div>
          </div>
        )}
      </div>
    </Dialog>
  );
}
