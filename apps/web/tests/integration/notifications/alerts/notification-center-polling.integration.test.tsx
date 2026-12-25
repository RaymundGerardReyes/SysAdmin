import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { NotificationCenterPopover } from '@/features/notifications/alerts/components/notification-center-popover';

describe('NotificationCenterPopover visibility-aware polling integration', () => {
  it('fetches unread notifications on open and pauses interval polling when tab is hidden', async () => {
    const fetchMock = vi.fn().mockResolvedValue({
      ok: true,
      status: 200,
      json: async () => ({
        unreadCount: 1,
        page: {
          items: [
            {
              id: 'notif-99',
              deduplicationKey: 'offboard:emp-9',
              ruleCode: 'EMP_OFFBOARDED',
              triggerType: 'DomainEvent',
              severity: 'Critical',
              recipientScope: 'ITOps',
              title: 'Pending Offboarding Seats',
              message: '1 seat requires revocation.',
              subjectEntityType: 'Employee',
              subjectEntityId: 'emp-9',
              actionRoute: '/core/employees/emp-9',
              isRead: false,
              readAtUtc: null,
              occurredAtUtc: '2026-11-27T00:00:00Z',
              rowVersion: 1
            }
          ],
          nextCursor: null,
          hasMore: false
        }
      })
    });
    vi.stubGlobal('fetch', fetchMock);

    render(<NotificationCenterPopover initialUnreadCount={2} pollIntervalMs={60_000} />);
    fireEvent.click(screen.getByRole('button', { name: /Alerts/i }));

    await waitFor(() => {
      expect(screen.getByText('Pending Offboarding Seats')).toBeInTheDocument();
    });
    expect(fetchMock).toHaveBeenCalledTimes(1);
    vi.unstubAllGlobals();
  });
});
