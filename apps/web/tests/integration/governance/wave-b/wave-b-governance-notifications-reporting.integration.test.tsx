import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AuditEventDetailDrawer } from '@/features/governance/audit/components/audit-event-detail-drawer';
import { AuditTrailTable } from '@/features/governance/audit/components/audit-trail-table';
import { OutboxDlqTable } from '@/features/governance/outbox/components/outbox-dlq-table';
import { NotificationList } from '@/features/notifications/alerts/components/notification-list';
import { SheetExportCard } from '@/features/reporting/exports/components/sheet-export-card';

describe('Wave B (v1.5.0) Governance, Notifications & Reporting Export integration', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('loads redacted field diffs in AuditEventDetailDrawer via GET /api/v1/governance/audit/events/{id}', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(
      new Response(
        JSON.stringify({
          id: 'aud-1',
          commandName: 'Core.UpdateDepartment',
          actionType: 'Command',
          actorType: 'User',
          actorId: 'usr-admin',
          resultStatus: 'Succeeded',
          correlationId: 'corr-1',
          idempotencyKey: 'idem-1',
          clientIpAddress: '127.0.0.1',
          targetEntityType: 'Department',
          targetEntityId: 'dept-1',
          auditReason: 'Quarterly reorg',
          errorCode: null,
          errorMessage: null,
          occurredAtUtc: '2026-12-05T00:00:00Z',
          changes: [
            { entityType: 'Department', entityId: 'dept-1', fieldName: 'Name', oldValueJson: '"Ops"', newValueJson: '"Platform Ops"' }
          ]
        }),
        { status: 200, headers: { 'Content-Type': 'application/json' } }
      )
    );

    render(
      <AuditTrailTable
        initialItems={[
          {
            id: 'aud-1',
            commandName: 'Core.UpdateDepartment',
            actionType: 'Command',
            actorType: 'User',
            actorId: 'usr-admin',
            resultStatus: 'Succeeded',
            correlationId: 'corr-1',
            clientIpAddress: '127.0.0.1',
            targetEntityType: 'Department',
            targetEntityId: 'dept-1',
            auditReason: 'Quarterly reorg',
            errorCode: null,
            occurredAtUtc: '2026-12-05T00:00:00Z',
            changes: []
          }
        ]}
        initialNextCursor={null}
        initialHasMore={false}
      />
    );

    expect(screen.getByRole('link', { name: /inspect changes for core\.updatedepartment/i }))
      .toHaveAttribute('href', '/governance/audit?eventId=aud-1#selected-record');
    render(<AuditEventDetailDrawer auditEventId="aud-1" />);
    await waitFor(() => expect(screen.getByText(/Department\.Name/)).toBeInTheDocument());
    expect(screen.getByText('"Platform Ops"')).toBeInTheDocument();
  });

  it('replays a dead-lettered outbox message with mandatory auditReason and Idempotency-Key', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
      const url = String(input);
      if (url.includes('/replay') && init?.method === 'POST') {
        return new Response(
          JSON.stringify({ outboxMessageId: 'ob-1', priorReplayCount: 0, requeuedAtUtc: '2026-12-05T01:00:00Z' }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      return new Response('[]', { status: 200, headers: { 'Content-Type': 'application/json' } });
    });

    render(
      <OutboxDlqTable
        initialItems={[
          {
            id: 'ob-1',
            eventType: 'EduQuest.Domain.Reporting.Events.ReportingExportRequestedDomainEvent',
            payloadJson: '{}',
            correlationId: 'corr-ob-1',
            attemptCount: 5,
            lastError: 'Transient upstream 503',
            occurredAtUtc: '2026-12-05T00:00:00Z',
            deadLetteredAtUtc: '2026-12-05T00:05:00Z'
          }
        ]}
      />
    );

    fireEvent.click(screen.getByRole('button', { name: /replay outbox message ob-1/i }));
    fireEvent.change(screen.getByLabelText(/replay audit reason/i), {
      target: { value: 'Upstream Google Sheets recovered; replay export' }
    });
    fireEvent.click(screen.getByRole('button', { name: /confirm replay/i }));

    await waitFor(() => expect(screen.getByText(/Requeued outbox message ob-1/i)).toBeInTheDocument());
    const [url, init] = fetchMock.mock.calls[0] as [string, RequestInit];
    expect(url).toBe('/api/v1/governance/outbox/dead-letters/ob-1/replay');
    expect(new Headers(init.headers).get('Idempotency-Key')).toMatch(/^outbox-replay-/);
  });

  it('calls dedicated /dismiss and /read-all notification endpoints and dispatches Reporting sheet export', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input) => {
      const url = String(input);
      if (url.endsWith('/dismiss')) {
        return new Response(JSON.stringify({ notificationId: 'n-1', isRead: true, isDismissed: true, rowVersion: 2 }), {
          status: 200,
          headers: { 'Content-Type': 'application/json' }
        });
      }
      if (url.endsWith('/read-all')) {
        return new Response(JSON.stringify({ updatedCount: 1, markedAtUtc: '2026-12-05T01:00:00Z' }), {
          status: 200,
          headers: { 'Content-Type': 'application/json' }
        });
      }
      return new Response(
        JSON.stringify({
          reportKey: 'SubscriptionDueSummary',
          isDryRun: false,
          queuedOutboxEventId: 'evt-99',
          estimatedRowCount: 12,
          dispatchedAtUtc: '2026-12-05T01:00:00Z'
        }),
        { status: 200, headers: { 'Content-Type': 'application/json' } }
      );
    });

    render(
      <div>
        <NotificationList
          initialItems={[
            {
              id: 'n-1',
              deduplicationKey: 'dk-1',
              ruleCode: 'DUE_7D',
              triggerType: 'SubscriptionDue',
              severity: 'Warning',
              recipientScope: '*',
              title: 'Renewal due soon',
              message: 'GitHub renewal in 7 days',
              subjectEntityType: 'Subscription',
              subjectEntityId: 'sub-1',
              actionRoute: '/billing/subscriptions/sub-1',
              isRead: false,
              readAtUtc: null,
              occurredAtUtc: '2026-12-05T00:00:00Z',
              rowVersion: 1
            }
          ]}
        />
        <SheetExportCard />
      </div>
    );

    fireEvent.click(screen.getByRole('button', { name: /mark all read/i }));
    await waitFor(() => expect(fetchMock).toHaveBeenCalledWith('/api/v1/notifications/read-all', expect.anything()));

    fireEvent.click(screen.getByRole('button', { name: /^dismiss$/i }));
    await waitFor(() => expect(fetchMock).toHaveBeenCalledWith('/api/v1/notifications/n-1/dismiss', expect.anything()));

    fireEvent.click(screen.getByRole('button', { name: /queue live export/i }));
    await waitFor(() => expect(screen.getByText(/Outbox Event ID: evt-99/i)).toBeInTheDocument());
  });
});
