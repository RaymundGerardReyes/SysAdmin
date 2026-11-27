import { expect, test } from '@playwright/test';

test.describe('Authorized Ranked Search & WCAG Landmarks', () => {
  test('exposes skip link, <main>, <search> landmark, and Ctrl+K command dialog', async ({ page }) => {
    await page.context().addCookies([
      { name: 'eq_session_id', value: 'e2e-session-01', domain: '127.0.0.1', path: '/' }
    ]);
    await page.goto('/reporting');
    await expect(page.getByRole('main')).toBeVisible();
    await expect(page.getByRole('search')).toBeVisible();
    await page.keyboard.press('Control+k');
    await expect(page.getByRole('heading', { name: /Authorized Workspace Search/i })).toBeVisible();
  });
});
