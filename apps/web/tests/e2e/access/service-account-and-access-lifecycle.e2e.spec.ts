import { expect, test } from '@playwright/test';

const AUTH_COOKIE = {
  name: 'eq_session_id',
  value: 'e2e-session-01',
  domain: '127.0.0.1',
  path: '/'
};

test.describe('Service Account & Employee Access Lifecycle', () => {
  test('registers a vault-referenced service account and grants an employee seat via native modal dialogs', async ({
    page
  }) => {
    await page.context().addCookies([AUTH_COOKIE]);

    await page.route('**/api/v1/access/service-accounts', async (route) => {
      if (route.request().method() === 'POST') {
        await route.fulfill({
          status: 201,
          contentType: 'application/json',
          body: JSON.stringify({
            id: '22222222-2222-4222-8222-222222222222',
            serviceId: '11111111-1111-4111-8111-111111111111',
            accountIdentifier: 'ops-shared@figma.internal',
            displayLabel: 'Shared Design Org',
            isSharedAccount: true,
            externalStatus: 'Active',
            verificationStatus: 'Unverified',
            rowVersion: 1
          })
        });
        return;
      }
      await route.continue();
    });

    await page.route('**/api/v1/access/assignments/grant', async (route) => {
      await route.fulfill({
        status: 201,
        contentType: 'application/json',
        body: JSON.stringify({
          assignmentId: 'asg-e2e-1',
          serviceId: '11111111-1111-4111-8111-111111111111',
          serviceAccountId: '22222222-2222-4222-8222-222222222222',
          employeeId: '33333333-3333-4333-8333-333333333333',
          accessRole: 'Editor',
          status: 'Active',
          rowVersion: 1
        })
      });
    });

    await page.goto('/access/assignments');
    await expect(page.getByRole('heading', { name: /Access Entitlements/i })).toBeVisible();

    await page.getByRole('button', { name: /Register Service Account/i }).click();
    await page.getByLabel(/Service UUID/i).fill('11111111-1111-4111-8111-111111111111');
    await page.getByLabel(/Account Identifier/i).fill('ops-shared@figma.internal');
    await page.getByLabel(/Display Label/i).fill('Shared Design Org');
    await page.getByLabel(/Credential Vault Reference/i).fill('vault://FIGMA/OPS_SHARED');
    await page.getByLabel(/Shared vendor account/i).check();
    await page.getByRole('button', { name: /Register Service Account/i }).last().click();

    await expect(page.getByText('ops-shared@figma.internal')).toBeVisible();
    await expect(page.getByText('Shared Credential')).toBeVisible();

    await page.getByRole('button', { name: /Grant Employee Seat/i }).click();
    await page.getByLabel(/Service Account UUID/i).fill('22222222-2222-4222-8222-222222222222');
    await page.getByLabel(/Employee UUID/i).fill('33333333-3333-4333-8333-333333333333');
    await page.getByRole('button', { name: /^Grant Seat$/i }).click();

    await expect(page.getByText('Employee Seat: Active')).toBeVisible();
  });
});
