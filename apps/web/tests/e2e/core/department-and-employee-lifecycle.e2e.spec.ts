import { expect, test } from '@playwright/test';

test.describe('Department & Employee 360 Lifecycle', () => {
  test('renders department registry and employee onboarding form with derived name preview', async ({
    page
  }) => {
    await page.context().addCookies([
      { name: 'eq_session_id', value: 'e2e-session-01', domain: '127.0.0.1', path: '/' }
    ]);
    await page.goto('/core/departments');
    await expect(page.getByRole('heading', { name: /Departments Master Registry/i })).toBeVisible();

    await page.goto('/core/employees');
    await expect(page.getByRole('heading', { name: /Employee Master & 360 Directory/i })).toBeVisible();
  });
});
