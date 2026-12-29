import { expect, test } from '@playwright/test';

const AUTH_COOKIE = {
  name: 'eq_session_id',
  value: 'e2e-session-01',
  domain: '127.0.0.1',
  path: '/'
};

test.describe('Subscription Billing & Append-Only Payment Ledger', () => {
  test('creates an Unverified subscription, verifies next due date, and records an append-only payment with Idempotency-Key', async ({
    page
  }) => {
    await page.context().addCookies([AUTH_COOKIE]);

    const serviceId = '019b0000-0000-7000-8000-000000000012';
    await page.route('**/api/v1/access/services*', async (route) => {
      await route.fulfill({ json: {
        items: [{ id: serviceId, businessId: 'SVC-E2E01', name: 'Billing Test Service', category: 'SaaS', status: 'Active' }],
        nextCursor: null, hasMore: false
      } });
    });

    await page.route('**/api/v1/billing/subscriptions', async (route) => {
      if (route.request().method() === 'POST') {
        expect(route.request().postDataJSON()).toMatchObject({ serviceId, businessId: null });
        await route.fulfill({
          status: 201,
          contentType: 'application/json',
          body: JSON.stringify({
            id: '44444444-4444-4444-8444-444444444444',
            businessId: 'SUB-FIGMA01',
            serviceId,
            planName: 'Organization',
            cycle: 'Monthly',
            expectedAmount: 2500,
            currencyCode: 'PHP',
            verificationStatus: 'Unverified',
            rowVersion: 1
          })
        });
        return;
      }
      await route.continue();
    });

    await page.route('**/api/v1/billing/subscriptions/*/verify-due', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          subscriptionId: '44444444-4444-4444-8444-444444444444',
          verifiedNextDueDate: '2026-12-15',
          verificationStatus: 'Verified',
          calculatedDueStatus: 'Upcoming',
          rowVersion: 2
        })
      });
    });

    let paymentIdemKey: string | null = null;
    await page.route('**/api/v1/billing/payments', async (route) => {
      if (route.request().method() === 'POST') {
        paymentIdemKey = route.request().headers()['idempotency-key'] ?? null;
        await route.fulfill({
          status: 201,
          contentType: 'application/json',
          body: JSON.stringify({
            id: 'pay-e2e-1',
            businessId: 'PAY-202601',
            subscriptionId: '44444444-4444-4444-8444-444444444444',
            amount: 2500,
            currencyCode: 'PHP',
            paidOnDate: '2026-11-05',
            entryStatus: 'Recorded',
            rowVersion: 1
          })
        });
        return;
      }
      await route.continue();
    });

    await page.goto('/billing/subscriptions');
    await page.getByRole('button', { name: /Register Subscription/i }).click();
    const registration = page.getByRole('dialog');
    await registration.getByRole('combobox', { name: /Catalog Service/i }).fill('Billing Test Service');
    await registration.getByRole('option', { name: /Billing Test Service/i }).click();
    await page.getByLabel(/Plan Name/i).fill('Organization');
    await registration.getByLabel(/Expected Amount/i).fill('2500');
    await registration.getByRole('button', { name: 'Register Subscription' }).click();

    await expect(page.getByText('Unverified Due Date')).toBeVisible();
    await page.getByRole('button', { name: /Verify due date for SUB-FIGMA01/i }).click();
    await page.getByLabel(/Verified Next Due Date/i).fill('2026-12-15');
    await page.getByRole('button', { name: /Confirm Verified Due Date/i }).click();
    await expect(page.getByText(/Upcoming.*\(2026-12-15\)/i)).toBeVisible();

    await page.goto('/billing/subscriptions/44444444-4444-4444-8444-444444444444/payments');
    await expect(page.getByText(/Entries are permanent/i)).toBeVisible();
    await page.getByRole('button', { name: /Record Payment/i }).click();
    await page.getByLabel(/Amount \(/i).fill('2500');
    await page.getByLabel(/Period Start/i).fill('2026-11-01');
    await page.getByLabel(/Period End/i).fill('2026-11-30');
    await page.getByLabel(/Paid On Date/i).fill('2026-11-05');
    await page.getByLabel(/Payment Method/i).fill('Corporate Card');
    await page.getByRole('button', { name: 'Review payment' }).click();
    await page.getByRole('button', { name: 'Confirm payment' }).click();

    await expect(page.getByText('PAY-202601')).toBeVisible();
    expect(paymentIdemKey).toMatch(/^pay-record-/);
  });
});
