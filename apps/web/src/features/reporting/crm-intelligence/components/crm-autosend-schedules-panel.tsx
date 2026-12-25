'use client';

import Link from 'next/link';
import { useCallback, useEffect, useState } from 'react';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  formatUtcInZone,
  listCrmAutoSendSchedules,
  listCrmReportDeliveries,
  toggleCrmAutoSendScheduleStatus,
  triggerCrmAutoSendScheduleNow
} from '../api/crm-distribution.client';
import type { CrmAutoSendSchedule, CrmReportDelivery } from '../api/crm-distribution.types';
import './crm-intelligence.css';

export function CrmAutoSendSchedulesPanel() {
  const [schedules, setSchedules] = useState<readonly CrmAutoSendSchedule[]>([]);
  const [deliveries, setDeliveries] = useState<readonly CrmReportDelivery[]>([]);
  const [loading, setLoading] = useState(true);
  const [busyId, setBusyId] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const refresh = useCallback(async () => {
    setLoading(true);
    setApiError(null);
    try {
      const [s, d] = await Promise.all([listCrmAutoSendSchedules(), listCrmReportDeliveries()]);
      setSchedules(s);
      setDeliveries(d);
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Unable to load schedules and deliveries.' }, 500));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { void refresh(); }, [refresh]);

  const handleToggle = async (s: CrmAutoSendSchedule) => {
    setBusyId(s.id);
    setNotice(null);
    try {
      const updated = await toggleCrmAutoSendScheduleStatus(s.id, s.status === 'Active');
      setSchedules((prev) => prev.map((x) => (x.id === updated.id ? updated : x)));
      setNotice(`Schedule ${updated.scheduleBusinessId} is now ${updated.status}.`);
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Failed to update schedule status.' }, 500));
    } finally {
      setBusyId(null);
    }
  };

  const handleRunNow = async (s: CrmAutoSendSchedule) => {
    setBusyId(s.id);
    setNotice(null);
    try {
      const updated = await triggerCrmAutoSendScheduleNow(s.id);
      setSchedules((prev) => prev.map((x) => (x.id === updated.id ? updated : x)));
      setNotice(`Triggered immediate test dispatch for ${updated.scheduleBusinessId}.`);
      setTimeout(() => { void refresh(); }, 1500);
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Failed to trigger schedule run.' }, 500));
    } finally {
      setBusyId(null);
    }
  };

  return (
    <div className="flex flex-col gap-5">
      <section className="rounded-xl border border-border-subtle bg-surface-card p-5">
        <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
          <div>
            <h2 className="m-0 text-base font-bold text-text-primary">Automated Time-Frame Auto-Send Schedules</h2>
            <p className="mt-0.5 mb-0 text-xs text-text-muted">
              Create schedules from Tab 1 or Tab 2 via &ldquo;Forward or Schedule to Google Chat&rdquo;.
            </p>
          </div>
          <Button type="button" disabled={loading} onClick={() => void refresh()}>
            {loading ? 'Refreshing...' : 'Refresh'}
          </Button>
        </div>

        <UnderstandableErrorSummary error={apiError} />
        {notice ? <AlertBanner tone="success" title={notice} /> : null}

        {schedules.length === 0 && !loading ? (
          <p className="m-0 rounded-lg border border-border-subtle bg-surface-muted p-4 text-xs text-text-muted">
            No automated CRM auto-send schedules configured yet.
          </p>
        ) : (
          <div tabIndex={0} role="region" aria-label="Automated schedules table" className="eq-crm-table-wrapper rounded-lg border border-border-subtle">
            <table className="w-full text-left text-xs">
              <thead>
                <tr className="border-b border-border-subtle bg-[#F5EDF9] text-[#39164B]">
                  <th scope="col" className="px-3 py-2 font-semibold">Schedule</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Cadence &amp; Next Runs</th>
                  <th scope="col" className="px-3 py-2 font-semibold">View Control &amp; Formats</th>
                  <th scope="col" className="px-3 py-2 font-semibold">OAuth &amp; Status</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Actions</th>
                </tr>
              </thead>
              <tbody>
                {schedules.map((s) => (
                  <tr key={s.id} className="border-b border-border-subtle/50 align-top">
                    <th scope="row" className="px-3 py-2 font-semibold">
                      <div>{s.title}</div>
                      <div className="font-mono text-[11px] text-text-muted">{s.scheduleBusinessId} · {s.reportKind} · {s.sourceKind}</div>
                    </th>
                    <td data-label="Cadence" className="px-3 py-2">
                      <div className="font-semibold">{s.cadence} @ {s.localSendTime} ({s.ianaTimeZone})</div>
                      <div className="text-[11px] text-text-muted">Window: {s.effectiveFromDate} → {s.effectiveUntilDate || 'Open'}</div>
                      {s.upcomingRunsUtc.length > 0 ? (
                        <div className="mt-1 text-[11px] text-[#7A159D]">Next: {formatUtcInZone(s.upcomingRunsUtc[0], s.ianaTimeZone)}</div>
                      ) : null}
                    </td>
                    <td data-label="View Control" className="px-3 py-2">
                      <Badge tone="accent">{s.visibilityMode}</Badge>
                      <div className="mt-1 text-[11px] text-text-muted">
                        Formats: {s.formats.join(', ').toUpperCase()} · {s.authorizedViewerEmails.length} viewer email(s)
                      </div>
                    </td>
                    <td data-label="Status" className="px-3 py-2">
                      <div className="flex flex-wrap gap-1">
                        <Badge tone={s.status === 'Active' ? 'success' : s.status === 'RequiresOAuthReconnect' ? 'danger' : 'warning'}>
                          {s.status}
                        </Badge>
                        <Badge tone={s.ownerChatConnected ? 'success' : 'danger'}>
                          {s.ownerChatConnected ? 'Chat OAuth OK' : s.ownerChatStatus}
                        </Badge>
                      </div>
                      {s.lastRunStatus ? <div className="mt-1 text-[11px] text-text-muted">Last: {s.lastRunStatus}</div> : null}
                    </td>
                    <td data-label="Actions" className="px-3 py-2">
                      <div className="flex flex-wrap gap-1.5">
                        <Button type="button" disabled={busyId === s.id} onClick={() => void handleRunNow(s)}>Run Now</Button>
                        <Button type="button" disabled={busyId === s.id} onClick={() => void handleToggle(s)}>
                          {s.status === 'Active' ? 'Pause' : 'Resume'}
                        </Button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>

      <section className="rounded-xl border border-border-subtle border-t-4 border-t-[#C29D24] bg-surface-card p-5">
        <h2 className="mt-0 mb-3 text-base font-bold text-[#694A00]">
          Google Chat Delivery &amp; Email Viewer Audit Ledger ({deliveries.length})
        </h2>
        {deliveries.length === 0 ? (
          <p className="m-0 text-xs text-text-muted">No CRM reports forwarded to Google Chat yet.</p>
        ) : (
          <div tabIndex={0} role="region" aria-label="Delivery audit ledger" className="eq-crm-table-wrapper rounded-lg border border-border-subtle">
            <table className="w-full text-left text-xs">
              <thead>
                <tr className="border-b border-border-subtle bg-surface-muted">
                  <th scope="col" className="px-3 py-2 font-semibold">Delivery</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Visibility &amp; Status</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Authorized Viewer Emails &amp; Views</th>
                  <th scope="col" className="px-3 py-2 font-semibold">Shared Portal</th>
                </tr>
              </thead>
              <tbody>
                {deliveries.map((d) => (
                  <tr key={d.id} className="border-b border-border-subtle/50 align-top">
                    <th scope="row" className="px-3 py-2 font-semibold">
                      <div>{d.title}</div>
                      <div className="font-mono text-[11px] text-text-muted">{d.deliveryBusinessId} · {d.windowLabel}</div>
                    </th>
                    <td data-label="Status" className="px-3 py-2">
                      <Badge tone={d.deliveryStatus === 'Delivered' ? 'success' : d.deliveryStatus === 'Failed' ? 'danger' : 'warning'}>
                        {d.deliveryStatus}
                      </Badge>
                      <div className="mt-1 text-[11px] text-text-muted">{d.visibilityMode}</div>
                      {d.failureDetail ? <div className="mt-1 text-[11px] text-status-danger">{d.failureDetail}</div> : null}
                    </td>
                    <td data-label="Viewer Emails" className="px-3 py-2">
                      {d.viewerGrants.length === 0 ? (
                        <span className="text-text-muted">Space members</span>
                      ) : (
                        <ul className="m-0 list-none p-0">
                          {d.viewerGrants.map((g) => (
                            <li key={g.grantId} className="mb-0.5 text-[11px]">
                              <strong>{g.normalizedEmail}</strong> — {g.deliveryStatus}
                              {g.firstViewedAtUtc ? ' · Viewed' : ''}{g.downloadCount > 0 ? ` · ${g.downloadCount} dl` : ''}
                            </li>
                          ))}
                        </ul>
                      )}
                    </td>
                    <td data-label="Shared Link" className="px-3 py-2">
                      <Link href={`/reporting/crm-intelligence/shared/${d.id}`} className="font-semibold text-[#7A159D] underline">
                        Open Vault View →
                      </Link>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </section>
    </div>
  );
}
