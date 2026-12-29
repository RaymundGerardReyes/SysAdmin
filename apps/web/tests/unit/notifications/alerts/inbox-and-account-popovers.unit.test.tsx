import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { AccountMenu, formatRole } from '@/components/navigation/account-menu';
import { NotificationCenterPopover } from '@/features/notifications/alerts/components/notification-center-popover';
import { NotificationList } from '@/features/notifications/alerts/components/notification-list';
import {
  formatRelativeTime, groupNotifications, severityTone, shortenRecordKeys
} from '@/features/notifications/alerts/notification-presentation';
import type { NotificationItemDto } from '@/features/notifications/api/notifications.client';

const alert = (id: string, patch: Partial<NotificationItemDto> = {}): NotificationItemDto => ({
  id, deduplicationKey: id, ruleCode: null, triggerType: 'AccessGranted', severity: 'Info', recipientScope: 'Admin',
  title: 'Protected Credential Ready', message: `Release ${id}`, subjectEntityType: 'CredentialRelease',
  subjectEntityId: id, actionRoute: `/access/credential-releases/${id}`, isRead: false, readAtUtc: null,
  occurredAtUtc: `2026-12-0${id}T00:00:00Z`, rowVersion: 1, ...patch
});
const overdue = alert('4', { severity: 'Critical', title: 'Subscription Overdue', subjectEntityType: 'Subscription' });
const json = (data: unknown, status = 200) =>
  new Response(JSON.stringify(data), { status, headers: { 'Content-Type': 'application/json' } });

describe('Alert inbox', () => {
  afterEach(() => vi.restoreAllMocks());

  it('collapses repeats under the newest alert without losing any', () => {
    const groups = groupNotifications([alert('1'), overdue, alert('3'), alert('2')]);
    expect(groups.map((g) => [g.latest.id, g.earlier.map((e) => e.id)])).toEqual([['4', []], ['3', ['2', '1']]]);
  });

  it('formats severity, record keys and time for reading', () => {
    expect(severityTone('High')).toBe('danger');
    expect(shortenRecordKeys('Access 01a24b4e-0e69-762c-9962-f2e0d6b2d7f8 granted')).toBe('Access 01a24b4e… granted');
    const now = Date.parse('2026-12-29T12:00:00Z');
    expect(formatRelativeTime('2026-12-29T09:00:00Z', now)).toBe('3 hr. ago');
    expect(formatRelativeTime('2026-12-06T12:00:00Z', now)).toBe('2026-12-06');
  });

  it('puts urgent alerts first and marks a whole group read', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async () => json({ isRead: true, rowVersion: 2 }));
    const onDelta = vi.fn();
    render(<NotificationList grouped showMarkAllRead={false} onUnreadDelta={onDelta} initialItems={[alert('1'), alert('2'), overdue]} />);
    expect(screen.getAllByRole('heading').map((h) => h.textContent)).toEqual(['Needs attention', 'Updates']);
    expect(screen.queryByText('Release 1')).not.toBeVisible();
    fireEvent.click(screen.getByRole('button', { name: 'Show 1 earlier' }));
    expect(screen.getByText('Release 1')).toBeVisible();
    fireEvent.click(screen.getByRole('button', { name: 'Mark 2 Read' }));
    await waitFor(() => expect(onDelta).toHaveBeenCalledWith(-2));
    expect(fetchMock).toHaveBeenCalledTimes(2);
  });

  it('reports a failed update and counts only the alerts that were saved', async () => {
    vi.spyOn(globalThis, 'fetch')
      .mockResolvedValueOnce(json({ isRead: true, rowVersion: 2 }))
      .mockResolvedValueOnce(json({ status: 409, detail: 'Changed elsewhere.' }, 409));
    const onDelta = vi.fn();
    render(<NotificationList grouped onUnreadDelta={onDelta} initialItems={[alert('1'), alert('2')]} />);
    fireEvent.click(screen.getByRole('button', { name: 'Mark 2 Read' }));
    expect(await screen.findByRole('alert')).toBeInTheDocument();
    expect(onDelta).toHaveBeenCalledExactlyOnceWith(-1);
  });

  it('says the inbox failed to load instead of claiming it is empty', async () => {
    vi.spyOn(globalThis, 'fetch').mockRejectedValue(new TypeError('offline'));
    render(<NotificationCenterPopover compact />);
    expect(await screen.findByText('Alerts could not be loaded.')).toBeInTheDocument();
    expect(screen.queryByText(/No active operational alerts/)).toBeNull();
  });
});

describe('Account menu', () => {
  const session = { actorId: '1', email: 'alex@example.test', displayName: 'Alex Cruz', sessionId: 's',
    roles: ['SYSTEM_ADMIN'], permissions: ['Notifications.ListUserNotifications'], isAuthenticated: true };

  it('shows readable roles and only the shortcuts this person may open', () => {
    render(<AccountMenu session={session} />);
    const panel = within(document.getElementById('workspace-account')!);
    expect(panel.getByText('System admin')).toBeInTheDocument();
    expect(panel.getByText(session.email)).toBeInTheDocument();
    expect(panel.getAllByRole('link', { hidden: true }).map((link) => link.textContent)).toEqual(['Notifications']);
    expect(formatRole('HR')).toBe('HR');
  });

  it('keeps the person informed when sign-out fails', async () => {
    vi.spyOn(globalThis, 'fetch').mockResolvedValue(json({ status: 503 }, 503));
    render(<AccountMenu session={session} />);
    fireEvent.click(screen.getByRole('button', { name: 'Sign Out', hidden: true }));
    expect(await screen.findByText(/You are still signed in/)).toBeInTheDocument();
    vi.restoreAllMocks();
  });
});
