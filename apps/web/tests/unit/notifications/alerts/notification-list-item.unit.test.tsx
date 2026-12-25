import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { NotificationList } from '@/features/notifications/alerts/components/notification-list';

describe('NotificationList unit', () => {
  it('marks notification as read and notifies unread counter delta', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: async () => ({
          notificationId: 'notif-1',
          isRead: true,
          isDismissed: false,
          rowVersion: 2
        })
      })
    );
    const onDelta = vi.fn();

    render(
      <NotificationList
        onUnreadDelta={onDelta}
        initialItems={[
          {
            id: 'notif-1',
            deduplicationKey: 'due:sub-1:2026-12-01',
            ruleCode: 'BILLING_DUE_7D',
            triggerType: 'FutureDue',
            severity: 'Warning',
            recipientScope: 'Finance',
            title: 'Figma Organization Due Soon',
            message: 'Verified next due date is 2026-12-01.',
            subjectEntityType: 'Subscription',
            subjectEntityId: 'sub-1',
            actionRoute: '/billing/subscriptions/sub-1',
            isRead: false,
            readAtUtc: null,
            occurredAtUtc: '2026-11-27T00:00:00Z',
            rowVersion: 1
          }
        ]}
      />
    );

    expect(screen.getByText('Unread')).toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Mark Read' }));

    await waitFor(() => {
      expect(onDelta).toHaveBeenCalledWith(-1);
      expect(screen.queryByText('Unread')).not.toBeInTheDocument();
    });
    vi.unstubAllGlobals();
  });
});
