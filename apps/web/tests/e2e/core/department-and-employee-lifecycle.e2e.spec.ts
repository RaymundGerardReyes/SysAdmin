import { expect, test } from '@playwright/test';

const AUTH_COOKIE = {
  name: 'eq_session_id',
  value: 'e2e-session-01',
  domain: '127.0.0.1',
  path: '/'
};

test.describe('Department & Employee 360 Lifecycle', () => {
  test('validates DEPT-* format and creates department with Idempotency-Key', async ({ page }) => {
    await page.context().addCookies([AUTH_COOKIE]);

    let idemKey: string | null = null;
    await page.route('**/api/v1/core/departments', async (route) => {
      if (route.request().method() === 'POST') {
        idemKey = route.request().headers()['idempotency-key'] ?? null;
        await route.fulfill({
          status: 201,
          contentType: 'application/json',
          body: JSON.stringify({
            id: '11111111-1111-4111-8111-111111111111',
            businessId: 'DEPT-OPS01',
            name: 'Operations',
            rowVersion: 1
          })
        });
        return;
      }
      await route.continue();
    });

    await page.goto('/core/departments');
    await expect(page.getByRole('heading', { level: 1, name: 'Departments' })).toBeVisible();

    await page.getByText('Add department', { exact: true }).click();
    await page.getByLabel(/Department Business ID/i).fill('invalid');
    await page.getByLabel(/Department Name/i).fill('Operations');
    await page.getByRole('button', { name: /Create Department/i }).click();
    await expect(page.getByText(/Must match DEPT-<ALPHANUMERIC> format/i)).toBeVisible();

    await page.getByLabel(/Department Business ID/i).fill('DEPT-OPS01');
    await page.getByRole('button', { name: /Create Department/i }).click();
    await expect(page.getByRole('link', { name: 'DEPT-OPS01' })).toBeVisible();
    expect(idemKey).toMatch(/^dept-create-/);
  });

  test('computes read-only derived full name preview and enforces endDate >= startDate', async ({
    page
  }) => {
    await page.context().addCookies([AUTH_COOKIE]);
    await page.goto('/core/employees');
    await expect(page.getByRole('heading', { level: 1, name: 'Employees' })).toBeVisible();

    await page.getByLabel(/First Name/i).fill('Maria');
    await page.getByLabel(/Middle Name/i).fill('Santos');
    await page.getByLabel(/Last Name/i).fill('Reyes');
    await expect(page.getByText('Maria Santos Reyes')).toBeVisible();

    await page.getByLabel(/Employee ID/i).fill('EMP-1001');
    await page.getByLabel(/Work Email/i).fill('maria@eduquest.internal');
    const employeeForm = page.locator('form').filter({ has: page.getByRole('button', { name: /Save Employee Record/i }) });
    await employeeForm.getByRole('combobox', { name: /Department/i }).click();
    await employeeForm.locator('[role=option]:not([aria-disabled=true])').first().click();
    await page.getByLabel(/Job Title/i).fill('Operations Lead');
    await page.getByLabel(/Start Date/i).fill('2026-06-15');
    await page.getByLabel(/End Date/i).fill('2026-06-01');
    await page.getByRole('button', { name: /Save Employee Record/i }).click();

    await expect(
      page.getByText(/Employment end date must be on or after the start date/i)
    ).toBeVisible();
  });
});
