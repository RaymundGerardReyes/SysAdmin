import { expect, test } from '@playwright/test';

const AUTH_COOKIE = {
  name: 'eq_session_id',
  value: 'e2e-session-01',
  domain: '127.0.0.1',
  path: '/'
};

test.describe('Governance Audit, Safe Restore & Section Visibility', () => {
  test('hides a root heading with descendant cascade and blocks restoring child while parent is hidden', async ({
    page
  }) => {
    await page.context().addCookies([AUTH_COOKIE]);

    await page.route('**/api/v1/governance/section-visibility/hide', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          documentKey: 'ops-handbook',
          normalizedRootHiddenPaths: ['sec-1'],
          cascadedDescendantPaths: ['sec-1.1']
        })
      });
    });

    await page.goto('/governance/section-visibility');
    await expect(page.getByRole('heading', { name: /Heading-Based Section Visibility/i })).toBeVisible();

    await page.getByLabel(/Select sec-1$/i).check();
    await page.getByRole('button', { name: /Hide Selected \(1 Root\)/i }).click();
    await expect(page.getByText(/Cascaded child sections \(1\)/i)).toBeVisible();

    await page.locator('#hide-sec-reason').fill('Quarterly governance review redaction.');
    await page.getByRole('button', { name: /Hide Selected Sections/i }).click();

    await expect(page.getByText('Blocked by sec-1')).toBeVisible();
    await page.getByRole('button', { name: /Restore section sec-1\.1/i }).click();
    await expect(page.getByText(/Parent Section Still Hidden/i)).toBeVisible();
  });

  test('renders immutable audit ledger with search landmark', async ({ page }) => {
    await page.context().addCookies([AUTH_COOKIE]);
    await page.goto('/governance/audit');
    await expect(page.getByRole('heading', { level: 1, name: 'Audit & versions' })).toBeVisible();
    await expect(page.locator('search').getByRole('searchbox', { name: 'Filter by Entity Type' })).toBeVisible();
  });
});
