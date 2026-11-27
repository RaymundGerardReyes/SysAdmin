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

    await page.route('**/api/v1/billing/subscriptions', async (route) => {
      if (route.request().method() === 'POST') {
        await route.fulfill({
          status: 201,
          contentType: 'application/json',
          body: JSON.stringify({
            id: '44444444-4444-4444-8444-444444444444',
            businessId: 'SUB-FIGMA01',
            serviceId: '11111111-1111-4111-8111-111111111111',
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
    await page.getByLabel(/Subscription ID/i).fill('SUB-FIGMA01');
    await page.getByLabel(/Service UUID/i).fill('11111111-1111-4111-8111-111111111111');
    await page.getByLabel(/Plan Name/i).fill('Organization');
    await page.getByRole('button', { name: /Create Subscription/i }).click();

    await expect(page.getByText('Unverified Due Date')).toBeVisible();
    await page.getByRole('button', { name: /Verify due date for SUB-FIGMA01/i }).click();
    await page.getByRole('button', { name: /Confirm Verified Due Date/i }).click();
    await expect(page.getByText(/Upcoming.*\(2026-12-15\)/i)).toBeVisible();

    await page.goto('/billing/subscriptions/44444444-4444-4444-8444-444444444444/payments');
    await expect(page.getByText(/REVOKE UPDATE, DELETE, TRUNCATE ON billing\.payments/i)).toBeVisible();
    await page.getByRole('button', { name: /Record Payment/i }).click();
    await page.getByRole('button', { name: /Record ₱2,500\.00/i }).click();

    await expect(page.getByText('PAY-202601')).toBeVisible();
    expect(paymentIdemKey).toMatch(/^pay-record-/);
  });
});
