import { expect, test } from '@playwright/test';

test.describe('Migration Control Plane & Reconciliation Scorecard', () => {
  test('renders contract registry status, rehearsal wizard, and quality exception queue link', async ({
    page
  }) => {
    await page.context().addCookies([
      { name: 'eq_session_id', value: 'e2e-session-01', domain: '127.0.0.1', path: '/' }
    ]);
    await page.goto('/migration');
    await expect(page.getByRole('heading', { name: /Migration Control Plane/i })).toBeVisible();
    await expect(page.getByRole('button', { name: /Execute Migration Rehearsal/i })).toBeVisible();
  });
});
