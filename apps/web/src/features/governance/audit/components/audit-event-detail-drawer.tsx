'use client';

import Link from 'next/link';
import { useEffect, useState } from 'react';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { formatIsoDate } from '@/lib/utils/dates';
import { getAuditEventById, type AuditEventDetailDto } from '../api/audit.client';

const APPEND_ONLY_ENTITIES = new Set(['Payment', 'NotificationDelivery', 'AuditEvent']);

export interface AuditEventDetailDrawerProps {
  readonly auditEventId: string;
  readonly onClose: () => void;
}

export function AuditEventDetailDrawer({ auditEventId, onClose }: AuditEventDetailDrawerProps) {
  const [detail, setDetail] = useState<AuditEventDetailDto | null>(null);
  const [loading, setLoading] = useState(true);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setApiError(null);
    getAuditEventById(auditEventId)
      .then((res) => {
        if (!cancelled) setDetail(res);
      })
      .catch((err) => {
        if (cancelled) return;
        setApiError(
          err instanceof ApiClientError
            ? err.translated
            : translateProblemDetails({ detail: 'Failed to load audit event details.' }, 500)
        );
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });
    return () => {
      cancelled = true;
    };
  }, [auditEventId]);

  const canSafeRestore =
    Boolean(detail?.targetEntityType && detail?.targetEntityId) &&
    !APPEND_ONLY_ENTITIES.has(detail?.targetEntityType ?? '');

  return (
    <ModalDialog
      open
      title={detail ? `Audit Event — ${detail.commandName}` : 'Audit Event Details'}
      description={detail ? `${detail.actorType}:${detail.actorId} · ${formatIsoDate(detail.occurredAtUtc)}` : undefined}
      onClose={onClose}
    >
      <UnderstandableErrorSummary error={apiError} />
      {loading ? (
        <p>Loading redacted audit event details...</p>
      ) : detail ? (
        <div style={{ display: 'grid', gap: '1rem' }}>
          <dl style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(11rem, 1fr))', gap: '0.5rem', margin: 0, fontSize: '0.875rem' }}>
            <div>
              <dt style={{ color: 'var(--text-muted)' }}>Result</dt>
              <dd style={{ margin: '0.2rem 0 0' }}>
                <Badge variant={detail.resultStatus === 'Succeeded' ? 'success' : 'danger'}>
                  {detail.resultStatus}
                </Badge>
              </dd>
            </div>
            <div>
              <dt style={{ color: 'var(--text-muted)' }}>Correlation ID</dt>
              <dd style={{ margin: '0.2rem 0 0' }}><code>{detail.correlationId}</code></dd>
            </div>
            <div>
              <dt style={{ color: 'var(--text-muted)' }}>Target</dt>
              <dd style={{ margin: '0.2rem 0 0' }}>
                {detail.targetEntityType ? `${detail.targetEntityType} (${detail.targetEntityId ?? '—'})` : '—'}
              </dd>
            </div>
            {detail.auditReason ? (
              <div>
                <dt style={{ color: 'var(--text-muted)' }}>Audit Reason</dt>
                <dd style={{ margin: '0.2rem 0 0' }}>{detail.auditReason}</dd>
              </div>
            ) : null}
          </dl>

          {detail.errorCode ? (
            <div style={{ fontSize: '0.875rem', color: 'var(--status-danger)' }}>
              <strong>{detail.errorCode}:</strong> {detail.errorMessage ?? 'Operation failed.'}
            </div>
          ) : null}

          <section aria-labelledby="audit-diff-heading">
            <h2 id="audit-diff-heading" style={{ fontSize: '1rem', margin: '0 0 0.5rem' }}>
              Redacted Field Changes ({detail.changes.length})
            </h2>
            {detail.changes.length === 0 ? (
              <p style={{ color: 'var(--text-muted)', margin: 0 }}>No field-level mutations recorded for this event.</p>
            ) : (
              <ul style={{ listStyle: 'none', padding: 0, margin: 0, maxBlockSize: '15rem', overflowY: 'auto', display: 'grid', gap: '0.5rem' }}>
                {detail.changes.map((c, idx) => (
                  <li key={`${c.entityId}-${c.fieldName}-${idx}`} style={{ border: '1px solid var(--border-subtle)', borderRadius: '0.5rem', padding: '0.5rem 0.75rem', fontSize: '0.85rem' }}>
                    <strong>{c.entityType}.{c.fieldName}</strong>
                    <div>Old: <code>{c.oldValueJson ?? 'null'}</code></div>
                    <div>New: <code>{c.newValueJson ?? 'null'}</code></div>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
            {canSafeRestore ? (
              <Link
                href={`/governance/audit/restore/${encodeURIComponent(detail.targetEntityType!)}/${encodeURIComponent(detail.targetEntityId!)}`}
                className="eq-btn eq-btn-primary"
                style={{ textDecoration: 'none' }}
              >
                Open Safe Restore
              </Link>
            ) : <span />}
            <Button type="button" onClick={onClose}>Close</Button>
          </div>
        </div>
      ) : (
        <div style={{ display: 'flex', justifyContent: 'flex-end' }}>
          <Button type="button" onClick={onClose}>Close</Button>
        </div>
      )}
    </ModalDialog>
  );
}
