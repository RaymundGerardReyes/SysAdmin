import { expect, test } from '@playwright/test';
import { setupBiginE2e } from './zoho-bigin.e2e.fixtures';

test.describe('Zoho Bigin Tab 2 Activity Intelligence & Tab 3 Auto-Send E2E (E2E-035 .. E2E-050)', () => {
  const openTab2 = async (page: import('@playwright/test').Page) => {
    await page.goto('/reporting/crm-intelligence');
    await expect(page.getByText(/Admin Verified/i)).toBeVisible();
    await page.getByRole('tab', { name: /Activity Intelligence/i }).click();
  };

  test('E2E-035: Tab 2 auto-selects Live API and hides both Audit & Schedule file pickers', async ({ page }) => {
    await setupBiginE2e(page);
    await openTab2(page);
    await expect(page.getByRole('radio', { name: /Zoho Bigin Live API Gateway/i })).toBeChecked();
    await expect(page.getByLabel(/^Audit Log Export/i)).toHaveCount(0);
    await expect(page.getByLabel(/^Optional Schedule Export/i)).toHaveCount(0);
  });

  test('E2E-036: Analyze Live Bigin Activity posts useZohoBiginLive=true and planCompleteConfirmed=true', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await openTab2(page);
    await page.getByRole('button', { name: /Analyze Live Bigin Activity & Talk KPI/i }).click();
    await expect(page.getByText(/Activity edits recorded/i).first()).toBeVisible();
    const call = captured.find((c) => c.url.includes('/activity-logs/analyze'));
    expect((call?.body as { useZohoBiginLive?: boolean; planCompleteConfirmed?: boolean })?.useZohoBiginLive).toBe(true);
    expect((call?.body as { planCompleteConfirmed?: boolean })?.planCompleteConfirmed).toBe(true);
  });

  test('E2E-037: Tab 2 displays 15-minute burst Talk KPI and Planned Schedule metrics', async ({ page }) => {
    await setupBiginE2e(page);
    await openTab2(page);
    await page.getByRole('button', { name: /Analyze Live Bigin Activity & Talk KPI/i }).click();
    await expect(page.getByText(/Planned entries recorded/i).first()).toBeVisible();
  });

  test('E2E-038: Actor Detail View displays 9-column tagged events for selected person', async ({ page }) => {
    await setupBiginE2e(page);
    await openTab2(page);
    await page.getByRole('button', { name: /Analyze Live Bigin Activity & Talk KPI/i }).click();
    await expect(page.getByText(/Discovery Call/i)).toBeVisible();
    await expect(page.getByText(/Metro School Renewal/i)).toBeVisible();
    await expect(page.getByText(/COUNTED - first eligible/i)).toBeVisible();
  });

  test('E2E-039: Tab 2 Export Excel (.xlsx) in Live mode succeeds', async ({ page }) => {
    await setupBiginE2e(page);
    await openTab2(page);
    await page.getByRole('button', { name: /Export Excel/i }).click();
    await expect(page.getByText(/Downloaded EduQuest_Activity\.xlsx/i)).toBeVisible();
  });

  test('E2E-040: Tab 2 Export CSV (.csv) in Live mode succeeds', async ({ page }) => {
    await setupBiginE2e(page);
    await openTab2(page);
    await page.getByRole('button', { name: /Export CSV/i }).click();
    await expect(page.getByText(/Downloaded EduQuest_Activity\.csv/i)).toBeVisible();
  });

  test('E2E-041: Tab 2 Export All People A3 PDF (.pdf) in Live mode succeeds', async ({ page }) => {
    await setupBiginE2e(page);
    await openTab2(page);
    await page.getByRole('button', { name: /Export All People A3 PDF/i }).click();
    await expect(page.getByText(/Downloaded EduQuest_Activity\.pdf/i)).toBeVisible();
  });

  test('E2E-042: Actor Detail Single-Person PDF export sends selectedPerson with useZohoBiginLive=true', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await openTab2(page);
    await page.getByRole('button', { name: /Analyze Live Bigin Activity & Talk KPI/i }).click();
    await page.getByRole('button', { name: /Export.*PDF/i }).last().click();
    await expect.poll(() => captured.some((c) => c.url.includes('/activity-logs/export'))).toBe(true);
    const body = captured.find((c) => c.url.includes('/activity-logs/export'))!.body as { selectedPerson?: string; useZohoBiginLive?: boolean };
    expect(body.selectedPerson).toBe('Ana Reyes');
    expect(body.useZohoBiginLive).toBe(true);
  });

  test('E2E-043: Tab 2 Forward modal dispatches ActivityLogs report immediately in Live mode', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await openTab2(page);
    await page.getByRole('button', { name: /Forward \/ Schedule to Google Chat/i }).click();
    await page.getByLabel(/Private 1:1 DMs to Authorized Emails/i).click();
    await page.getByLabel(/Add Workspace \/ External Email/i).fill('mgr@eduquest.internal');
    await page.getByRole('button', { name: /^Add$/i }).click();
    await page.getByRole('button', { name: /Forward to Google Chat Now/i }).click();
    await expect(page.getByText(/CRMDLV-00001/i)).toBeVisible();
    const call = captured.find((c) => c.url.includes('/reporting/crm/forward'));
    expect((call?.body as { reportKind?: string })?.reportKind).toBe('ActivityLogs');
  });

  test('E2E-044: Tab 2 saves Daily ZohoBiginLiveApi ActivityLogs auto-send schedule', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await openTab2(page);
    await page.getByRole('button', { name: /Forward \/ Schedule to Google Chat/i }).click();
    await page.getByLabel(/Private 1:1 DMs to Authorized Emails/i).click();
    await page.getByLabel(/Add Workspace \/ External Email/i).fill('mgr@eduquest.internal');
    await page.getByRole('button', { name: /^Add$/i }).click();
    await page.getByLabel(/Create Automated Time-Frame Schedule/i).click();
    await page.getByLabel(/^Daily$/i).click();
    await page.getByRole('button', { name: /Save Auto-Send Schedule/i }).click();
    await expect(page.getByText(/CRMSCH-00001/i)).toBeVisible();
    const call = captured.find((c) => c.url.includes('/reporting/crm/schedules') && c.method === 'POST');
    expect((call?.body as { sourceKind?: string; cadence?: string })?.sourceKind).toBe('ZohoBiginLiveApi');
    expect((call?.body as { cadence?: string })?.cadence).toBe('Daily');
  });

  test('E2E-045: Switching Tab 2 to Manual Audit Export reveals both file pickers & confirmation checkbox', async ({ page }) => {
    await setupBiginE2e(page);
    await openTab2(page);
    await page.getByLabel(/Upload Manual Audit Export/i).click();
    await expect(page.getByLabel(/^Audit Log Export/i)).toBeVisible();
    await expect(page.getByLabel(/^Optional Schedule Export/i)).toBeVisible();
    await expect(page.getByLabel(/^Confirm optional schedule export/i)).toBeVisible();
  });

  test('E2E-046: Tab 3 lists ZohoBiginLiveApi schedule with IANA timezone & Chat OAuth OK badge', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('tab', { name: /Auto-Send Schedules/i }).click();
    await expect(page.getByText(/Weekly Live Bigin Itineraries/i).first()).toBeVisible();
    await expect(page.getByText(/ZohoBiginLiveApi/i)).toBeVisible();
    await expect(page.getByText(/Chat OAuth OK/i)).toBeVisible();
  });

  test('E2E-047: Tab 3 Run Now button triggers immediate test dispatch', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('tab', { name: /Auto-Send Schedules/i }).click();
    await page.getByRole('button', { name: /^Run Now$/i }).click();
    await expect(page.getByText(/Triggered immediate test dispatch for CRMSCH-00001/i)).toBeVisible();
  });

  test('E2E-048: Tab 3 Pause and Resume buttons toggle schedule status badge', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('tab', { name: /Auto-Send Schedules/i }).click();
    await page.getByRole('button', { name: /^Pause$/i }).click();
    await expect(page.getByText(/CRMSCH-00001 is now Paused/i)).toBeVisible();
    await page.getByRole('button', { name: /^Resume$/i }).click();
    await expect(page.getByText(/CRMSCH-00001 is now Active/i)).toBeVisible();
  });

  test('E2E-049: Tab 3 Delivery Audit Ledger renders viewer grants and Open Vault View link', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('tab', { name: /Auto-Send Schedules/i }).click();
    await expect(page.getByText(/mgr@eduquest\.internal/i)).toBeVisible();
    await expect(page.getByRole('link', { name: /Open Vault View/i })).toHaveAttribute('href', /\/reporting\/crm-intelligence\/shared\//);
  });

  test('E2E-050: Tab 3 exposes keyboard-scrollable table regions and shows error summary on 500', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('tab', { name: /Auto-Send Schedules/i }).click();
    await expect(page.locator('.eq-crm-table-wrapper[tabindex="0"][role="region"]').first()).toBeVisible();

    await page.route('**/api/v1/reporting/crm/schedules', (r) =>
      r.fulfill({ status: 500, contentType: 'application/json', body: JSON.stringify({ title: 'Server Error', detail: 'Schedules unavailable.' }) })
    );
    await page.getByRole('button', { name: /^Refresh$/i }).click();
    await expect(page.getByText(/Schedules unavailable/i)).toBeVisible();
  });
});
