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
  test('registers a vault-referenced service account and grants an employee seat via native modal dialogs', async ({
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
        credentialVaultRef: 'vault://FIGMA/OPS_SHARED',
        externalStatus: 'Active',
        verificationStatus: 'Unverified',
        verifiedAtUtc: null,
        activeAssignmentCount: 0,
        rowVersion: 1
      }
    ];

    await page.route('**/api/v1/access/service-accounts*', async (route) => {
      if (route.request().method() === 'POST') {
        await route.fulfill({
          status: 201,
          contentType: 'application/json',
          body: JSON.stringify({
            id: SERVICE_ACCOUNT_UUID,
            serviceId: SERVICE_UUID,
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

    await page.goto('/access/assignments');
    await expect(page.getByRole('heading', { name: /Access Entitlements/i })).toBeVisible();

    await page.getByRole('button', { name: /Register Service Account/i }).click();
    await page.getByLabel(/Service UUID/i).fill(SERVICE_UUID);
    await page.getByLabel(/Account Identifier/i).fill('ops-shared@figma.internal');
    await page.getByLabel(/Display Label/i).fill('Shared Design Org');
    await page.getByLabel(/Credential Vault Reference/i).fill('vault://FIGMA/OPS_SHARED');
    await page.getByLabel(/Shared vendor account/i).check();
    await page.getByRole('button', { name: /Register Service Account/i }).last().click();

    await expect(page.getByText('ops-shared@figma.internal')).toBeVisible();
    await expect(page.getByText('Shared Credential')).toBeVisible();

    await page.getByRole('button', { name: /Grant Employee Seat/i }).click();

    const serviceAccountCombobox = page.getByRole('combobox', { name: /Service Account/i });
    await serviceAccountCombobox.click();
    await serviceAccountCombobox.fill('Shared Design Org');
    await page.getByRole('option', { name: /Shared Design Org/i }).click();

    const employeeCombobox = page.getByRole('combobox', { name: /Employee/i });
    await employeeCombobox.click();
    await employeeCombobox.fill('EMP-102');
    await page.getByRole('option', { name: /Ana Reyes/i }).click();

    await page.getByLabel(/Seat Role/i).fill('Editor');
    await page.getByRole('button', { name: /^Grant Seat$/i }).click();

    await expect(page.getByText('Employee Seat: Active')).toBeVisible();
    await expect(page.getByText('Ana Reyes (EMP-102)')).toBeVisible();

    expect(capturedGrantPayload).toEqual({
      serviceAccountId: SERVICE_ACCOUNT_UUID,
      employeeId: EMPLOYEE_UUID,
      accessRole: 'Editor'
    });
  });
});