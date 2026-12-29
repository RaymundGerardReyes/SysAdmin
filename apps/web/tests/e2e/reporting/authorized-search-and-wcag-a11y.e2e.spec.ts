import { expect, test } from '@playwright/test';

const AUTH_COOKIE = {
  name: 'eq_session_id',
  value: 'e2e-session-01',
  domain: '127.0.0.1',
  path: '/'
};

test.describe('Authorized Ranked Search & WCAG 2.2 Landmarks / Keyboard Accessibility', () => {
  test('opens Ctrl+K native <dialog> command search and renders authorized ranked hits', async ({
    page
  }) => {
    await page.context().addCookies([AUTH_COOKIE]);

    await page.route('**/api/v1/reporting/search*', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          queryText: 'Figma',
          returnedCount: 1,
          hits: [
            {
              domainCategory: 'Billing',
              entityType: 'Subscription',
              entityId: 'sub-1',
              businessId: 'SUB-FIGMA01',
              title: 'Figma Organization',
              subtitle: 'Monthly · PHP 2,500.00',
              routePath: '/billing/subscriptions/sub-1',
              matchTier: 1,
              rankScore: 0.99
            }
          ]
        })
      });
    });

    await page.goto('/reporting');
    const dialog = page.locator('dialog[open]');
    // The shortcut works only after hydration, so press it until the dialog opens.
    await expect(async () => {
      await page.keyboard.press('Control+k');
      await expect(dialog).toBeVisible({ timeout: 1000 });
    }).toPass();
    await expect(dialog).not.toHaveAttribute('role', 'dialog');
    await expect(dialog).not.toHaveAttribute('aria-modal', 'true');

    await page.getByLabel(/Search workspace records/i).fill('Figma');
    await dialog.getByRole('button', { name: /^Search$/i }).click();
    await expect(dialog.getByRole('link', { name: 'Figma Organization' })).toBeVisible();
  });

  test('verifies core WCAG landmarks, color-scheme meta, skip link, and keyboard-scrollable tables', async ({
    page
  }) => {
    await page.context().addCookies([AUTH_COOKIE]);

    for (const routePath of ['/overview', '/core/employees', '/billing/subscriptions', '/reporting']) {
      await page.goto(routePath);
      await expect(page.locator('html')).toHaveAttribute('lang', 'en');
      await expect(page.locator('meta[name="color-scheme"]')).toHaveAttribute('content', 'light dark');
      await expect(page.locator('a.skip-link[href="#main-content"]')).toHaveCount(1);
      await expect(page.locator('main')).toHaveCount(1);
      await expect(page.locator('h1#main-heading[tabindex="-1"]')).toHaveCount(1);
    }

    await page.goto('/overview');
    await expect(page.locator('.table-wrapper[tabindex="0"][role="region"]').first()).toBeVisible();
  });
});
