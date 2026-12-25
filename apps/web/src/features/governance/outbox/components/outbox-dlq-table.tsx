'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { DataTable } from '@/components/tables/data-table';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { formatIsoDate } from '@/lib/utils/dates';
import {
  listDeadLetterOutbox,
  replayDeadLetterOutbox,
  type DeadLetterOutboxItemDto
} from '../api/outbox.client';

export interface OutboxDlqTableProps {
  readonly initialItems: ReadonlyArray<DeadLetterOutboxItemDto>;
}

export function OutboxDlqTable({ initialItems }: OutboxDlqTableProps) {
  const [items, setItems] = useState<ReadonlyArray<DeadLetterOutboxItemDto>>(initialItems);
  const [target, setTarget] = useState<DeadLetterOutboxItemDto | null>(null);
  const [auditReason, setAuditReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleReplay = async (e: FormEvent) => {
    e.preventDefault();
    if (!target || isSubmitting) return;

    const reason = auditReason.trim();
    if (reason.length < 10) {
      setReasonError('Audit reason must be at least 10 characters.');
      return;
    }

    setReasonError(null);
    setApiError(null);
    setIsSubmitting(true);
    try {
      const res = await replayDeadLetterOutbox(target.id, reason);
      try {
        setItems(await listDeadLetterOutbox());
      } catch {
        setItems((prev) => prev.filter((item) => item.id !== target.id));
      }
      setStatusMessage(
        `Requeued outbox message ${res.outboxMessageId} (prior manual replays: ${String(res.priorReplayCount)}).`
      );
      setTarget(null);
      setAuditReason('');
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to replay dead-lettered outbox message.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <div>
      <UnderstandableErrorSummary error={apiError} />
      {statusMessage ? <AlertBanner tone="success" title={statusMessage} /> : null}

      <DataTable
        caption="Dead-Lettered Outbox Messages (Audited Manual Replay Cap: 3)"
        rows={items}
        getRowKey={(m) => m.id}
        columns={[
          { key: 'event', header: 'Event Type', isRowHeader: true, render: (m) => <code>{m.eventType.split('.').pop()}</code> },
          { key: 'correlation', header: 'Correlation ID', render: (m) => <code>{m.correlationId}</code> },
          { key: 'attempts', header: 'Attempts', align: 'end', render: (m) => <Badge variant="danger">{String(m.attemptCount)}</Badge> },
          { key: 'error', header: 'Last Error', render: (m) => m.lastError ?? '—' },
          { key: 'deadLettered', header: 'Dead-Lettered (UTC)', render: (m) => formatIsoDate(m.deadLetteredAtUtc) },
          {
            key: 'actions',
            header: 'Actions',
            render: (m) => (
              <Button
                type="button"
                variant="primary"
                aria-label={`Replay outbox message ${m.id}`}
                onClick={() => {
                  setApiError(null);
                  setReasonError(null);
                  setAuditReason('');
                  setTarget(m);
                }}
              >
                Replay Event
              </Button>
            )
          }
        ]}
      />

      {target ? (
        <ModalDialog
          open
          title="Replay Dead-Lettered Outbox Event"
          description={`Event: ${target.eventType} (${target.id})`}
          onClose={() => {
            if (!isSubmitting) setTarget(null);
          }}
        >
          <form onSubmit={handleReplay}>
            <AccessibleField id="outbox-replay-reason" label="Replay Audit Reason" hint="Minimum 10 characters" error={reasonError} required>
              {(aria) => (
                <Input
                  {...aria}
                  value={auditReason}
                  onChange={(e) => {
                    setAuditReason(e.target.value);
                    if (reasonError) setReasonError(null);
                  }}
                />
              )}
            </AccessibleField>
            <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
              <Button type="button" disabled={isSubmitting} onClick={() => setTarget(null)}>Cancel</Button>
              <Button type="submit" variant="primary" disabled={isSubmitting}>
                {isSubmitting ? 'Requeuing...' : 'Confirm Replay'}
              </Button>
            </div>
          </form>
        </ModalDialog>
      ) : null}
    </div>
  );
}
