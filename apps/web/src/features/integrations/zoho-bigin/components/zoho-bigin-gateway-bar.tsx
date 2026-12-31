'use client';

import { useMemo, useState } from 'react';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  disconnectZohoBigin,
  runZohoBiginPreflight,
  syncZohoBiginNow
} from '../api/zoho-bigin.client';
import type {
  ZohoBiginDataCenter,
  ZohoBiginPreflightReport,
  ZohoBiginStatus
} from '../api/zoho-bigin.types';
import { ZohoBiginConnectModal } from './zoho-bigin-connect-modal';

export interface ZohoBiginGatewayBarProps {
  readonly status: ZohoBiginStatus | null;
  readonly loading: boolean;
  readonly onRefreshStatus: () => Promise<void>;
}

export function ZohoBiginGatewayBar({ status, loading, onRefreshStatus }: ZohoBiginGatewayBarProps) {
  const [connectOpen, setConnectOpen] = useState(false);
  const [busy, setBusy] = useState<'sync' | 'backfill' | 'preflight' | 'disconnect' | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const preflight = useMemo<ZohoBiginPreflightReport | null>(() => {
    if (!status?.preflightSummaryJson) return null;
    try { return JSON.parse(status.preflightSummaryJson) as ZohoBiginPreflightReport; }
    catch { return null; }
  }, [status?.preflightSummaryJson]);

  const handleSync = async (fullBackfill: boolean) => {
    if (busy) return;
    setBusy(fullBackfill ? 'backfill' : 'sync');
    setApiError(null);
    setNotice(null);
    try {
      const res = await syncZohoBiginNow(fullBackfill);
      setNotice(
        `Zoho Bigin synced in ${res.durationMs}ms (${res.apiCallsUsed} GET call(s)): ${res.activeActivitiesUpserted} activities, ${res.deletedRecordsProcessed} deleted, +${res.auditEventsAppended} audit rows.${res.countDriftSummary ? ` Counts: ${res.countDriftSummary}` : ''}`
      );
      await onRefreshStatus();
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Zoho Bigin sync failed.' }, 500));
    } finally {
      setBusy(null);
    }
  };

  const handlePreflight = async () => {
    if (busy) return;
    setBusy('preflight');
    setApiError(null);
    setNotice(null);
    try {
      const pf = await runZohoBiginPreflight();
      setNotice(`Pre-flight ${pf.passed ? 'passed' : 'completed with warnings'} for ${pf.orgName ?? 'Bigin Org'} (${pf.orgTimeZone}).`);
      await onRefreshStatus();
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Pre-flight check failed.' }, 500));
    } finally {
      setBusy(null);
    }
  };

  const handleDisconnect = async () => {
    if (busy) return;
    setBusy('disconnect');
    setApiError(null);
    setNotice(null);
    try {
      await disconnectZohoBigin();
      setNotice('Disconnected Zoho Bigin API Gateway and cleared encrypted OAuth tokens.');
      await onRefreshStatus();
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Disconnect failed.' }, 500));
    } finally {
      setBusy(null);
    }
  };

  if (loading && !status) {
    return (
      <section className="rounded-xl border border-border-subtle bg-surface-card p-4 text-xs text-text-muted" role="status">
        Checking Zoho Bigin GET-Only API Gateway status...
      </section>
    );
  }

  if (status && !status.isEnabled) {
    return (
      <section className="rounded-xl border border-border-subtle bg-surface-card p-4">
        <div className="flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2 className="m-0 text-sm font-bold text-text-primary">Zoho Bigin Live API Gateway (GET-Only)</h2>
            <p className="mt-0.5 mb-0 text-xs text-text-muted">
              Disabled in server configuration. Set <code>Integrations__ZohoBigin__Enabled=true</code>, <code>Integrations__ZohoBigin__ClientId</code>, <code>ZOHO_BIGIN_OAUTH_CLIENT_SECRET</code>, and <code>ZOHO_BIGIN_TOKEN_ENCRYPTION_KEY</code> in root <code>.env</code> via <code>dotenvx</code> to enable live Bigin syncing (manual CSV/XLSX uploads remain available below).
            </p>
          </div>
          <Badge tone="warning">Disabled</Badge>
        </div>
      </section>
    );
  }

  const defaultDc = (status?.dataCenter as ZohoBiginDataCenter) || 'Us';

  return (
    <section aria-labelledby="zbigin-gateway-heading" className="rounded-xl border border-border-subtle bg-surface-card p-4">
      <div className="flex flex-wrap items-center justify-between gap-3">
        <div className="flex flex-wrap items-center gap-2">
          <h2 id="zbigin-gateway-heading" className="m-0 text-sm font-bold text-text-primary">
            Zoho Bigin Live API Gateway (GET-Only)
          </h2>
          {status?.isConnected ? (
            <>
              <Badge tone="success">Connected · {status.dataCenter}</Badge>
              <Badge tone={status.isAdminProfile ? 'success' : 'warning'}>
                {status.isAdminProfile ? 'Admin Verified' : 'Non-Admin Token Warning'}
              </Badge>
            </>
          ) : (
            <Badge tone="warning">{status?.status || 'Not Connected'}</Badge>
          )}
        </div>

        <div className="flex flex-wrap gap-2">
          {status?.isConnected ? (
            <>
              <Button type="button" variant="primary" disabled={busy !== null} onClick={() => void handleSync(false)}>
                {busy === 'sync' ? 'Syncing...' : 'Sync Now'}
              </Button>
              <Button type="button" disabled={busy !== null} onClick={() => void handleSync(true)}>
                {busy === 'backfill' ? 'Backfilling...' : 'Full Backfill'}
              </Button>
              <Button type="button" disabled={busy !== null} onClick={() => void handlePreflight()}>
                {busy === 'preflight' ? 'Checking...' : 'Pre-Flight Check'}
              </Button>
              <Button type="button" disabled={busy !== null} onClick={() => setConnectOpen(true)}>
                Reconnect
              </Button>
              <Button type="button" disabled={busy !== null} onClick={() => void handleDisconnect()}>
                Disconnect
              </Button>
            </>
          ) : (
            <Button type="button" variant="primary" onClick={() => setConnectOpen(true)}>
              Connect Zoho Bigin (.READ Only)
            </Button>
          )}
        </div>
      </div>

      <UnderstandableErrorSummary error={apiError} />
      {notice ? <div className="mt-2"><AlertBanner tone="success" title={notice} /></div> : null}

      {status?.isConnected ? (
        <>
          <div className="mt-3 flex flex-wrap gap-x-5 gap-y-1 text-xs text-text-muted" role="status">
            <span><strong>Org:</strong> {status.orgName ?? 'Bigin Org'} ({status.orgTimeZone})</span>
            <span><strong>Tasks:</strong> {status.cachedTasksCount}</span>
            <span><strong>Events:</strong> {status.cachedEventsCount}</span>
            <span><strong>Calls:</strong> {status.cachedCallsCount}</span>
            <span><strong>Notes:</strong> {status.cachedNotesCount}</span>
            <span><strong>Audit Ledger:</strong> {status.auditEventsCount} rows</span>
            <span><strong>Last Sync:</strong> {status.lastActivitySyncAtUtc ? new Date(status.lastActivitySyncAtUtc).toLocaleString() : 'Never'}</span>
          </div>

          {status.lastErrorMessage ? (
            <div className="mt-2">
              <AlertBanner tone="warning" title={`Last Sync Warning (${status.lastErrorCode ?? 'SYNC'})`}>
                {status.lastErrorMessage}
              </AlertBanner>
            </div>
          ) : null}

          <details className="mt-3 rounded-lg border border-border-subtle bg-surface-canvas px-3 py-2 text-xs">
            <summary className="cursor-pointer font-semibold text-text-primary">
              Pre-Flight Verification &amp; GET-Only Audit Compliance Boundaries
            </summary>
            {preflight ? (
              <ul className="mt-2 mb-2 list-disc pl-5 text-text-muted">
                {preflight.checks.map((c) => (
                  <li key={c.step}>
                    <strong>Step {c.step} ({c.name}):</strong> {c.passed ? (c.warning ? 'WARN' : 'OK') : 'FAIL'} — {c.detail}
                  </li>
                ))}
              </ul>
            ) : null}
            <p className="mt-2 mb-0 text-[11px] text-text-muted">
              <strong>GET-Only Boundaries:</strong> (1) Intermediate edits between 15-minute polls collapse to the latest edit per cycle; (2) deletions occurring <em>before</em> EduQuest&apos;s first snapshot lack Bigin relational links, whereas post-sync deletions retain full archived Account/Pipeline links permanently; (3) permanent Bigin purges expire at 120 days; (4) UI-only admin events (imports/exports, Toppings, role/workflow edits) require switching to Manual CSV/XLSX upload.
            </p>
          </details>
        </>
      ) : null}

      <ZohoBiginConnectModal
        open={connectOpen}
        onClose={() => setConnectOpen(false)}
        defaultDataCenter={defaultDc}
        requiredScopes={status?.requiredReadScopes ?? []}
        oAuthRedirectConfigured={status?.oAuthRedirectConfigured ?? false}
        onConnected={() => void onRefreshStatus()}
      />
    </section>
  );
}
