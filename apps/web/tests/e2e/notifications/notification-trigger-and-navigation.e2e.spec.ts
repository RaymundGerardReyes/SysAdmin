import { expect, test } from '@playwright/test';

test.describe('Notifications Inbox & Rule Configuration', () => {
  test('renders operational notification inbox and navigates to rule configuration', async ({ page }) => {
    await page.context().addCookies([
      { name: 'eq_session_id', value: 'e2e-session-01', domain: '127.0.0.1', path: '/' }
    ]);
    await page.goto('/notifications');
    await expect(page.getByRole('heading', { name: /Operational Notification Center/i })).toBeVisible();
    await page.getByRole('link', { name: /Configure Alert Rules/i }).click();
    await expect(page.getByRole('heading', { name: /Notification Rules Registry/i })).toBeVisible();
  });
});
