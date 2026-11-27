import { expect, test } from '@playwright/test';

test.describe('Governance Audit, Safe Restore & Section Visibility', () => {
  test('renders heading section visibility boundaries and hidden sections drawer', async ({ page }) => {
    await page.context().addCookies([
      { name: 'eq_session_id', value: 'e2e-session-01', domain: '127.0.0.1', path: '/' }
    ]);
    await page.goto('/governance/section-visibility');
    await expect(page.getByRole('heading', { name: /Heading-Based Section Visibility/i })).toBeVisible();
    await expect(page.getByRole('complementary', { name: /Hidden sections drawer/i })).toBeVisible();
  });
});
