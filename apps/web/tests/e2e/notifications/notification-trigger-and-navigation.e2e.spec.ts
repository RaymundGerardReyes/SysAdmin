import { expect, test } from '@playwright/test';

const AUTH_COOKIE = {
  name: 'eq_session_id',
  value: 'e2e-session-01',
  domain: '127.0.0.1',
  path: '/'
};

test.describe('Notifications Inbox, Popover Polling & Rule Configuration', () => {
  test('opens notification center, navigates to rule editor, and upserts a notification rule with Idempotency-Key', async ({
    page
  }) => {
    await page.context().addCookies([AUTH_COOKIE]);

    let ruleIdemKey: string | null = null;
    await page.route('**/api/v1/notifications/rules', async (route) => {
      if (route.request().method() === 'PUT') {
        ruleIdemKey = route.request().headers()['idempotency-key'] ?? null;
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            id: 'rule-e2e-1',
            code: 'BILLING_DUE_7D',
            name: 'Subscription Due Within 7 Days',
            triggerType: 'SubscriptionDueSoon',
            leadDays: 7,
            severity: 'Warning',
            targetRoleOrScope: 'Finance',
            isEnabled: true,
            description: null,
            rowVersion: 1
          })
        });
        return;
      }
      await route.continue();
    });

    await page.goto('/notifications');
    await expect(page.getByRole('heading', { name: /Operational Notification Center/i })).toBeVisible();

    await page.getByRole('link', { name: /Configure Alert Rules/i }).click();
    await expect(page.getByRole('heading', { name: /Notification Rules Registry/i })).toBeVisible();

    await page.getByRole('button', { name: /Save Notification Rule/i }).click();
    await expect(page.getByText('BILLING_DUE_7D')).toBeVisible();
    expect(ruleIdemKey).toMatch(/^notif-rule-/);
  });
});
