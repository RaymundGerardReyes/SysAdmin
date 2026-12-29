import { expect, test } from '@playwright/test';

const AUTH_COOKIE = {
  name: 'eq_session_id',
  value: 'e2e-session-01',
  domain: '127.0.0.1',
  path: '/'
};

const SERVICE_UUID = '11111111-1111-4111-8111-111111111111';
const SERVICE_ACCOUNT_UUID = '22222222-2222-4222-8222-222222222222';
const EMPLOYEE_UUID = '33333333-3333-4333-8333-333333333333';

test.describe('Service Account & Employee Access Lifecycle', () => {
  test('saves a login with its password and gives an employee access on the same page', async ({
    page
  }) => {
    await page.context().addCookies([AUTH_COOKIE]);

    const registeredAccounts = [
      {
        id: SERVICE_ACCOUNT_UUID,
        serviceId: SERVICE_UUID,
        serviceBusinessId: 'SVC-001',
        serviceName: 'Figma',
        accountIdentifier: 'ops-shared@figma.internal',
        displayLabel: 'Shared Design Org',
        isSharedAccount: true,
        hasStoredPassword: true,
        externalStatus: 'Active',
        verificationStatus: 'Unverified',
        verifiedAtUtc: null,
        activeAssignmentCount: 0,
        rowVersion: 1
      }
    ];

    await page.route('**/api/v1/access/service-accounts*', async (route) => {
      if (route.request().method() === 'POST') {
        expect(route.request().postDataJSON()).toMatchObject({ serviceId: SERVICE_UUID, password: 'Sample-Pass-1' });
        await route.fulfill({
          status: 201,
          contentType: 'application/json',
          body: JSON.stringify({
            id: SERVICE_ACCOUNT_UUID,
            serviceId: SERVICE_UUID,
            accountIdentifier: 'ops-shared@figma.internal',
            displayLabel: 'Shared Design Org',
            isSharedAccount: true,
            hasStoredPassword: true,
            externalStatus: 'Active',
            verificationStatus: 'Unverified',
            rowVersion: 1
          })
        });
        return;
      }

      if (route.request().method() === 'GET') {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify(registeredAccounts)
        });
        return;
      }

      await route.continue();
    });

    await page.route('**/api/v1/core/employees*', async (route) => {
      if (route.request().method() === 'GET') {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            items: [
              {
                id: EMPLOYEE_UUID,
                businessId: 'EMP-102',
                derivedFullName: 'Ana Reyes',
                workEmail: 'ana.reyes@eduquest.internal',
                departmentId: '44444444-4444-4444-8444-444444444444',
                departmentName: 'Product Design',
                jobTitle: 'Senior Designer',
                status: 'Active',
                duplicateReviewStatus: 'Clear',
                rowVersion: 1
              }
            ],
            nextCursor: null,
            hasMore: false
          })
        });
        return;
      }
      await route.continue();
    });

    let capturedGrantPayload: Record<string, unknown> | null = null;
    await page.route('**/api/v1/access/assignments/grant', async (route) => {
      capturedGrantPayload = route.request().postDataJSON() as Record<string, unknown>;
      await route.fulfill({
        status: 201,
        contentType: 'application/json',
        body: JSON.stringify({
          assignmentId: 'asg-e2e-1',
          serviceId: SERVICE_UUID,
          serviceAccountId: SERVICE_ACCOUNT_UUID,
          employeeId: EMPLOYEE_UUID,
          accessRole: 'Editor',
          status: 'Active',
          rowVersion: 1
        })
      });
    });

    await page.goto('/access/services/' + SERVICE_UUID);
    await expect(page.getByRole('heading', { name: '1. Logins' })).toBeVisible();

    await page.getByRole('button', { name: /Add login/i }).click();
    await expect(page.getByLabel(/Service UUID/i)).toHaveCount(0);
    await page.getByLabel(/Email address or username/i).fill('ops-shared@figma.internal');
    await page.getByLabel(/Name for this login/i).fill('Shared Design Org');
    await page.getByLabel(/^Password/).fill('Sample-Pass-1');
    await page.getByLabel(/Several people share this login/i).check();
    await page.getByRole('button', { name: /Save login/i }).last().click();

    await expect(page.getByText('ops-shared@figma.internal')).toBeVisible();
    await expect(page.getByText('Shared login')).toBeVisible();

    await page.getByRole('button', { name: /Give people access/i }).click();

    const serviceAccountCombobox = page.getByRole('combobox', { name: /^Login/i });
    await serviceAccountCombobox.click();
    await serviceAccountCombobox.fill('Shared Design Org');
    await page.getByRole('option', { name: /Shared Design Org/i }).click();

    const employeeCombobox = page.getByRole('combobox', { name: /Employee/i });
    await employeeCombobox.click();
    await employeeCombobox.fill('EMP-102');
    await page.getByRole('option', { name: /Ana Reyes/i }).click();

    await page.getByLabel(/Role in this service/i).fill('Editor');
    await page.getByRole('button', { name: 'Give access' }).click();

    await expect(page.getByText('Access: Active')).toBeVisible();
    await expect(page.getByText('Ana Reyes (EMP-102)', { exact: true })).toBeVisible();

    expect(capturedGrantPayload).toEqual({
      serviceAccountId: SERVICE_ACCOUNT_UUID,
      employeeId: EMPLOYEE_UUID,
      accessRole: 'Editor'
    });
  });
});

test('an unknown service never opens another account matrix', async ({ page }) => {
  await page.context().addCookies([AUTH_COOKIE]);
  await page.goto('/access/assignments?serviceId=missing');
  await expect(page.getByRole('heading', { name: 'Service unavailable' })).toBeVisible();
  await expect(page.getByRole('link', { name: 'Back to services' })).toHaveAttribute('href', '/access/services');
  await expect(page.getByRole('button', { name: 'Give people access' })).toHaveCount(0);
});
