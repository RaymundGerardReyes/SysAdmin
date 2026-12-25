'use client';

import { use, useEffect, useState } from 'react';
import Link from 'next/link';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  downloadSharedCrmReportFile,
  getSharedCrmReport
} from '@/features/reporting/crm-intelligence/api/crm-distribution.client';
import type { CrmSharedReportDetail } from '@/features/reporting/crm-intelligence/api/crm-distribution.types';

export default function SharedCrmReportViewerPage({
  params
}: {
  readonly params: Promise<{ deliveryId: string }>;
}) {
  const { deliveryId } = use(params);
  const [detail, setDetail] = useState<CrmSharedReportDetail | null>(null);
  const [error, setError] = useState<TranslatedUiError | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [busyFmt, setBusyFmt] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    void (async () => {
      setLoading(true);
      setError(null);
      try {
        setDetail(await getSharedCrmReport(deliveryId));
      } catch (err) {
        setError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Unable to load shared CRM report.' }, 500));
      } finally {
        setLoading(false);
      }
    })();
  }, [deliveryId]);

  const handleDownload = async (format: string) => {
    setBusyFmt(format);
    setNotice(null);
    try {
      const res = await downloadSharedCrmReportFile(deliveryId, format);
      setNotice(`Downloaded ${res.fileName}`);
    } catch (err) {
      setError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Download failed.' }, 500));
    } finally {
      setBusyFmt(null);
    }
  };

  return (
    <div className="flex flex-col gap-4">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <h1 id="main-heading" tabIndex={-1} className="m-0 text-2xl font-bold text-text-primary">
          Shared CRM Intelligence Report
        </h1>
        <Link href="/reporting/crm-intelligence" className="text-xs font-semibold text-[#7A159D] underline">
          ← Back to CRM Intelligence Studio
        </Link>
      </div>

      {loading ? <p className="text-sm text-text-muted">Verifying your email authorization…</p> : null}

      {error ? (
        <AlertBanner tone="danger" title={error.summary} correlationId={error.correlationId || undefined}>
          {error.actionableGuidance}
        </AlertBanner>
      ) : null}

      {notice ? <AlertBanner tone="success" title={notice} /> : null}

      {detail ? (
        <section className="rounded-xl border border-border-subtle border-t-4 border-t-[#7A159D] bg-surface-card p-5">
          <div className="flex flex-wrap items-start justify-between gap-3 border-b border-border-subtle pb-4">
            <div>
              <div className="flex flex-wrap items-center gap-2">
                <Badge tone="accent">{detail.deliveryBusinessId}</Badge>
                <Badge tone="neutral">{detail.reportKind}</Badge>
                <Badge tone={detail.isExpired ? 'danger' : 'success'}>
                  {detail.isExpired ? 'Snapshot Expired' : 'Email-Authorized Access'}
                </Badge>
              </div>
              <h2 className="mt-2 mb-1 text-lg font-bold text-text-primary">{detail.title}</h2>
              <p className="m-0 text-xs text-text-muted">
                Window: <strong>{detail.windowLabel}</strong> · Issued by <strong>{detail.senderDisplayName}</strong> ({detail.senderEmail})
              </p>
              {detail.purposeSummary ? (
                <p className="mt-1 mb-0 text-xs text-[#39164B]">Purpose: <strong>{detail.purposeSummary}</strong></p>
              ) : null}
            </div>

            <div className="flex flex-wrap gap-2">
              {detail.availableFormats.map((fmt) => (
                <Button
                  key={fmt}
                  type="button"
                  variant={fmt === 'xlsx' ? 'primary' : 'secondary'}
                  disabled={detail.isExpired || busyFmt !== null}
                  onClick={() => void handleDownload(fmt)}
                >
                  {busyFmt === fmt ? `Downloading .${fmt}...` : `Download .${fmt.toUpperCase()}`}
                </Button>
              ))}
            </div>
          </div>

          <div className="mt-4">
            <h3 className="mt-0 mb-2 text-xs font-bold uppercase text-text-muted">
              Included Staff Scope ({detail.includedActors.length})
            </h3>
            <div className="flex flex-wrap gap-1.5">
              {detail.includedActors.map((name) => (
                <Badge key={name} tone="neutral">{name}</Badge>
              ))}
            </div>
          </div>

          <p className="mt-4 mb-0 text-[11px] text-text-muted">
            Link expires: {new Date(detail.expiresAtUtc).toLocaleString()} · Primary file: <span className="font-mono">{detail.primaryFileName}</span>
          </p>
        </section>
      ) : null}
    </div>
  );
}
