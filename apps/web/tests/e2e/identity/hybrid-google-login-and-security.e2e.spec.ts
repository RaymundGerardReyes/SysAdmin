import { expect, test } from '@playwright/test';

test.describe('Hybrid Google Login & Zero-Trust Redirect Guard', () => {
  test('redirects unauthenticated workspace request to /login with sanitized returnTo', async ({
    page
  }) => {
    await page.goto('/core/employees');
    await expect(page).toHaveURL(/\/login\?returnTo=%2Fcore%2Femployees/);
    await expect(page.getByRole('heading', { name: /EduQuest Zero-Trust Sign In/i })).toBeVisible();
  });
});
