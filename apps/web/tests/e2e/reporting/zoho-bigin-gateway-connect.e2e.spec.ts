import { expect, test } from '@playwright/test';
import { makeStatus, setupBiginE2e } from './zoho-bigin.e2e.fixtures';

test.describe('Zoho Bigin Gateway Navigation, Connect & Pre-Flight E2E (E2E-001 .. E2E-018)', () => {
  test('E2E-001: /reporting renders Zoho Bigin Live API Gateway callout card', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting');
    await expect(page.getByRole('heading', { name: /Zoho Bigin Live API Gateway/i })).toBeVisible();
    await expect(page.getByRole('link', { name: /Open CRM Gateway & Reports/i })).toBeVisible();
  });

  test('E2E-002: Gateway callout navigates to /reporting/crm-intelligence with WCAG landmarks', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting');
    await page.getByRole('link', { name: /Open CRM Gateway & Reports/i }).click();
    await expect(page).toHaveURL(/\/reporting\/crm-intelligence/);
    await expect(page.locator('main#main-content')).toBeVisible();
    await expect(page.locator('h1#main-heading')).toHaveText(/CRM reports/i);
  });

  test('E2E-003: Disabled gateway shows explicit env-var configuration notice and Disabled badge', async ({ page }) => {
    await setupBiginE2e(page, makeStatus({ isEnabled: false, isConnected: false, status: 'Disabled' }));
    await page.goto('/reporting/crm-intelligence');
    await expect(page.getByText(/Integrations__ZohoBigin__Enabled=true/i)).toBeVisible();
    await expect(page.getByText('Disabled', { exact: true })).toBeVisible();
  });

  test('E2E-004: Disconnected gateway renders Connect Zoho Bigin (.READ Only) button', async ({ page }) => {
    await setupBiginE2e(page, makeStatus({ isConnected: false, status: 'NotConnected' }));
    await page.goto('/reporting/crm-intelligence');
    await expect(page.getByRole('button', { name: /Connect Zoho Bigin/i })).toBeVisible();
  });

  test('E2E-005: Clicking Connect opens native <dialog> with Admin Role banner', async ({ page }) => {
    await setupBiginE2e(page, makeStatus({ isConnected: false, status: 'NotConnected' }));
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Connect Zoho Bigin/i }).click();
    await expect(page.locator('dialog[open]')).toBeVisible();
    await expect(page.getByText(/Administrator Role Required/i)).toBeVisible();
  });

  test('E2E-006: Connect modal Data Center dropdown exposes all 8 Zoho Bigin regions', async ({ page }) => {
    await setupBiginE2e(page, makeStatus({ isConnected: false, status: 'NotConnected' }));
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Connect Zoho Bigin/i }).click();
    const opts = page.getByLabel(/Zoho Bigin Data Center Region/i).locator('option');
    await expect(opts).toHaveCount(8);
  });

  test('E2E-007: Self-Client mode shows .READ scopes and disables submit until token entered', async ({ page }) => {
    await setupBiginE2e(page, makeStatus({ isConnected: false, status: 'NotConnected', oAuthRedirectConfigured: false }));
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Connect Zoho Bigin/i }).click();
    await expect(page.getByText(/ZohoBigin\.modules\.tasks\.READ/i)).toBeVisible();
    await expect(page.getByRole('button', { name: /Connect & Verify Pre-Flight/i })).toBeDisabled();
  });

  test('E2E-008: Self-Client Copy Scopes button is clickable inside modal', async ({ page }) => {
    await setupBiginE2e(page, makeStatus({ isConnected: false, status: 'NotConnected', oAuthRedirectConfigured: false }));
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Connect Zoho Bigin/i }).click();
    await expect(page.getByRole('button', { name: /Copy Scopes/i })).toBeVisible();
    await page.getByRole('button', { name: /Copy Scopes/i }).click();
  });

  test('E2E-009: Self-Client submit sends POST /connect with CSRF header and connects gateway', async ({ page }) => {
    const { captured } = await setupBiginE2e(page, makeStatus({ isConnected: false, status: 'NotConnected', oAuthRedirectConfigured: false }));
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Connect Zoho Bigin/i }).click();
    await page.getByLabel(/Self-Client Grant Token/i).fill('1000.valid-self-client-code');
    await page.getByRole('button', { name: /Connect & Verify Pre-Flight/i }).click();
    await expect(page.getByText(/Admin Verified/i)).toBeVisible();
    const call = captured.find((c) => c.url.includes('/zoho-bigin/connect'));
    expect(call?.headers['x-requested-with']).toBe('XmlHttpRequest');
  });

  test('E2E-010: Self-Client 400 error displays error summary without closing modal', async ({ page }) => {
    await setupBiginE2e(page, makeStatus({ isConnected: false, status: 'NotConnected', oAuthRedirectConfigured: false }));
    await page.route('**/api/v1/integrations/zoho-bigin/connect', (r) =>
      r.fulfill({ status: 400, contentType: 'application/json', body: JSON.stringify({ title: 'Bad Request', detail: 'Grant token expired.' }) })
    );
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Connect Zoho Bigin/i }).click();
    await page.getByLabel(/Self-Client Grant Token/i).fill('1000.expired');
    await page.getByRole('button', { name: /Connect & Verify Pre-Flight/i }).click();
    await expect(page.locator('dialog[open]')).toBeVisible();
    await expect(page.getByText(/Grant token expired/i)).toBeVisible();
  });

  test('E2E-011: OAuth 2.0 Redirect mode calls /oauth-authorize-url', async ({ page }) => {
    const { captured } = await setupBiginE2e(page, makeStatus({ isConnected: false, status: 'NotConnected', oAuthRedirectConfigured: true }));
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Connect Zoho Bigin/i }).click();
    await page.getByRole('button', { name: /Authorize with Zoho Bigin/i }).click();
    await expect.poll(() => captured.some((c) => c.url.includes('/oauth-authorize-url'))).toBe(true);
  });

  test('E2E-012: OAuth callback query (?code=&state=) auto-connects and strips URL query', async ({ page }) => {
    await setupBiginE2e(page, makeStatus({ isConnected: false, status: 'NotConnected' }));
    await page.goto('/reporting/crm-intelligence?code=cb-code&state=Us:e2e1');
    await expect(page.getByText(/Connected Zoho Bigin/i)).toBeVisible();
    await expect(page).toHaveURL(/\/reporting\/crm-intelligence$/);
  });

  test('E2E-013: Connected bar displays Org, timezone, Admin badge, and cached module counts', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await expect(page.getByText(/Connected · Us/i)).toBeVisible();
    await expect(page.getByText(/Admin Verified/i)).toBeVisible();
    await expect(page.getByText(/EduQuest Bigin Org/i).first()).toBeVisible();
    await expect(page.getByText(/64 rows/i)).toBeVisible();
  });

  test('E2E-014: Non-admin token shows Non-Admin Token Warning and last sync warning banner', async ({ page }) => {
    await setupBiginE2e(page, makeStatus({ isAdminProfile: false, lastErrorCode: 'ZBIGIN_429', lastErrorMessage: 'Rate limit throttled' }));
    await page.goto('/reporting/crm-intelligence');
    await expect(page.getByText(/Non-Admin Token Warning/i)).toBeVisible();
    await expect(page.getByText(/Rate limit throttled/i)).toBeVisible();
  });

  test('E2E-015: Expanding <details> disclosure reveals all 5 Pre-Flight steps and 4 GET-only boundaries', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByText(/Pre-Flight Verification & GET-Only Audit Compliance Boundaries/i).click();
    await expect(page.getByText(/Step 1 \(Organization & Regional DC/i)).toBeVisible();
    await expect(page.getByText(/Step 5 \(Deleted Ledger/i)).toBeVisible();
    await expect(page.getByText(/GET-Only Boundaries:/i)).toBeVisible();
  });

  test('E2E-016: Clicking Pre-Flight Check posts /preflight and renders success notice', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Pre-Flight Check/i }).click();
    await expect(page.getByText(/Pre-flight passed for EduQuest Bigin Org/i)).toBeVisible();
  });

  test('E2E-017: Sync Now and Full Backfill post /sync and refresh cached counts', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /^Sync Now$/i }).click();
    await expect(page.getByText(/Zoho Bigin synced in 95ms/i)).toBeVisible();
    await expect(page.getByText(/72 rows/i)).toBeVisible();
    await page.getByRole('button', { name: /^Full Backfill$/i }).click();
    await expect.poll(() => captured.some((c) => c.url.includes('/zoho-bigin/sync') && (c.body as { fullBackfill?: boolean })?.fullBackfill === true)).toBe(true);
  });

  test('E2E-018: Disconnect calls DELETE /connection and returns to disconnected CTA', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /^Disconnect$/i }).click();
    await expect(page.getByText(/Disconnected Zoho Bigin API Gateway/i)).toBeVisible();
    await expect(page.getByRole('button', { name: /Connect Zoho Bigin/i })).toBeVisible();
  });
});
