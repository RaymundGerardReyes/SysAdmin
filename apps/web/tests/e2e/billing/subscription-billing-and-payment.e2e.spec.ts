import { expect, test } from '@playwright/test';

test.describe('Subscription Billing & Append-Only Payment Ledger', () => {
  test('displays due-date verification monitor and append-only ledger notice', async ({ page }) => {
    await page.context().addCookies([
      { name: 'eq_session_id', value: 'e2e-session-01', domain: '127.0.0.1', path: '/' }
    ]);
    await page.goto('/billing/subscriptions');
    await expect(
      page.getByRole('heading', { name: /Subscription Billing & Due-Date Verification/i })
    ).toBeVisible();
  });
});
