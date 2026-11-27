import { expect, test } from '@playwright/test';

const AUTH_COOKIE = {
  name: 'eq_session_id',
  value: 'e2e-session-01',
  domain: '127.0.0.1',
  path: '/'
};

test.describe('Hybrid Google Login, Session Security & Registry Sync', () => {
  test('redirects unauthenticated workspace requests to /login with encoded internal returnTo', async ({
    page
  }) => {
    await page.goto('/core/employees');
    await expect(page).toHaveURL(/\/login\?returnTo=%2Fcore%2Femployees/);
    await expect(page.getByRole('heading', { name: /EduQuest Zero-Trust Sign In/i })).toBeVisible();
  });

  test('renders Identity administration and executes dry-run Login Registry sync with Idempotency-Key', async ({
    page
  }) => {
    await page.context().addCookies([AUTH_COOKIE]);

    let capturedIdempotencyKey: string | null = null;
    await page.route('**/api/v1/migration/login-registry-sync/run', async (route) => {
      capturedIdempotencyKey = route.request().headers()['idempotency-key'] ?? null;
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          mode: 'DryRun',
          observedRows: 12,
          updatedShadowRows: 0,
          updatedUsers: 0,
          revokedSessions: 0,
          completedAtUtc: '2026-11-28T00:00:00Z'
        })
      });
    });

    await page.goto('/identity/users');
    await expect(page.getByRole('heading', { name: /Identity & Session Administration/i })).toBeVisible();

    await page.getByRole('link', { name: /Login Registry Sync Health/i }).click();
    await expect(page.getByRole('heading', { name: /Login Registry Sync Health/i })).toBeVisible();

    await page.getByRole('button', { name: /Run Dry-Run Diff/i }).click();
    await expect(page.getByRole('status')).toContainText(/Completed DryRun/i);
    expect(capturedIdempotencyKey).toMatch(/^sync-dryrun-/);
  });
});
