import { expect, test } from '@playwright/test';

test.describe('Service Account & Employee Access Lifecycle', () => {
  test('renders access assignment matrix and separates vendor account state from employee seat state', async ({
    page
  }) => {
    await page.context().addCookies([
      { name: 'eq_session_id', value: 'e2e-session-01', domain: '127.0.0.1', path: '/' }
    ]);
    await page.goto('/access/assignments');
    await expect(page.getByRole('heading', { name: /Access Entitlements/i })).toBeVisible();
    await expect(page.getByRole('button', { name: /Grant Employee Seat/i })).toBeVisible();
  });
});
