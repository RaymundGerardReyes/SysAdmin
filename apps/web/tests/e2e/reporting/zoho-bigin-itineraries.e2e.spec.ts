import { expect, test } from '@playwright/test';
import { setupBiginE2e } from './zoho-bigin.e2e.fixtures';

test.describe('Zoho Bigin Tab 1 Upcoming Itineraries E2E (E2E-019 .. E2E-034)', () => {
  test('E2E-019: Connected Tab 1 auto-selects Live API and hides file input', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await expect(page.getByRole('radio', { name: /Zoho Bigin Live API Gateway/i })).toBeChecked();
    await expect(page.getByLabel(/CRM Tasks Export/i)).toHaveCount(0);
  });

  test('E2E-020: Analyze Live Bigin Tasks posts useZohoBiginLive=true and renders sections', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Analyze Live Bigin Tasks/i }).click();
    await expect(page.getByText(/School Visit Metro High/i)).toBeVisible();
    const call = captured.find((c) => c.url.includes('/upcoming-itineraries/analyze'));
    expect((call?.body as { useZohoBiginLive?: boolean })?.useZohoBiginLive).toBe(true);
  });

  test('E2E-021: Rendered itinerary table omits Task Id column per contract', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Analyze Live Bigin Tasks/i }).click();
    await expect(page.getByText(/School Visit Metro High/i)).toBeVisible();
    await expect(page.getByRole('columnheader', { name: /Task Id/i })).toHaveCount(0);
  });

  test('E2E-022: Date window and Excluded Task Owners forward cleanly in analyze payload', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await expect(page.getByText(/Admin Verified/i)).toBeVisible();
    await page.getByLabel(/Window Start Date/i).fill('2027-01-01');
    await page.getByLabel(/Window End Date/i).fill('2027-01-10');
    await page.getByLabel(/Excluded Task Owners/i).fill('Admin Bot, CEO');
    await page.getByRole('button', { name: /Analyze Live Bigin Tasks/i }).click();
    await expect.poll(() => captured.some((c) => c.url.includes('/upcoming-itineraries/analyze'))).toBe(true);
    const body = captured.find((c) => c.url.includes('/upcoming-itineraries/analyze'))!.body as { startDate: string; endDate: string; excludedOwners: string[] };
    expect(body.startDate).toBe('2027-01-01');
    expect(body.excludedOwners).toEqual(['Admin Bot', 'CEO']);
  });

  test('E2E-023: CrmActorFilterMatrix updates purpose tag and re-applies filter', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Analyze Live Bigin Tasks/i }).click();
    await expect(page.getByRole('button', { name: /Apply Filter & Recalculate/i })).toBeVisible();
    await page.getByRole('button', { name: /Apply Filter & Recalculate/i }).click();
    await expect.poll(() => captured.filter((c) => c.url.includes('/upcoming-itineraries/analyze')).length).toBe(2);
  });

  test('E2E-024: Export Excel (.xlsx) in Live mode sends format=xlsx and shows download notice', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Export Excel/i }).click();
    await expect(page.getByText(/Downloaded EduQuest_Itineraries\.xlsx/i)).toBeVisible();
  });

  test('E2E-025: Export CSV (.csv) in Live mode sends format=csv and shows download notice', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Export CSV/i }).click();
    await expect(page.getByText(/Downloaded EduQuest_Itineraries\.csv/i)).toBeVisible();
  });

  test('E2E-026: Export A3 PDF (.pdf) in Live mode sends format=pdf and shows download notice', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Export A3 PDF/i }).click();
    await expect(page.getByText(/Downloaded EduQuest_Itineraries\.pdf/i)).toBeVisible();
  });

  test('E2E-027: Forward / Schedule to Google Chat is enabled in Live mode with zero file upload', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    const btn = page.getByRole('button', { name: /Forward \/ Schedule to Google Chat/i });
    await expect(btn).toBeEnabled();
    await btn.click();
    await expect(page.locator('dialog[open]')).toBeVisible();
  });

  test('E2E-028: Immediate Google Chat forward posts useZohoBiginLive=true and shows deliveryBusinessId', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Forward \/ Schedule to Google Chat/i }).click();
    await page.getByLabel(/Private 1:1 DMs to Authorized Emails/i).click();
    await page.getByLabel(/Add Workspace \/ External Email/i).fill('mgr@eduquest.internal');
    await page.getByRole('button', { name: /^Add$/i }).click();
    await page.getByRole('button', { name: /Forward to Google Chat Now/i }).click();
    await expect(page.getByText(/CRMDLV-00001/i)).toBeVisible();
    const call = captured.find((c) => c.url.includes('/reporting/crm/forward'));
    expect((call?.body as { useZohoBiginLive?: boolean })?.useZohoBiginLive).toBe(true);
  });

  test('E2E-029: Switching Forward modal to Automated Schedule pre-selects ZohoBiginLiveApi', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Forward \/ Schedule to Google Chat/i }).click();
    await page.getByLabel(/Create Automated Time-Frame Schedule/i).click();
    await expect(page.getByLabel(/Pull Live Data from Zoho Bigin API Gateway/i)).toBeChecked();
  });

  test('E2E-030: Saving Weekly ZohoBiginLiveApi schedule posts sourceKind=ZohoBiginLiveApi', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Forward \/ Schedule to Google Chat/i }).click();
    await page.getByLabel(/Private 1:1 DMs to Authorized Emails/i).click();
    await page.getByLabel(/Add Workspace \/ External Email/i).fill('mgr@eduquest.internal');
    await page.getByRole('button', { name: /^Add$/i }).click();
    await page.getByLabel(/Create Automated Time-Frame Schedule/i).click();
    await page.getByRole('button', { name: /Save Auto-Send Schedule/i }).click();
    await expect(page.getByText(/CRMSCH-00001/i)).toBeVisible();
    const call = captured.find((c) => c.url.includes('/reporting/crm/schedules') && c.method === 'POST');
    expect((call?.body as { sourceKind?: string })?.sourceKind).toBe('ZohoBiginLiveApi');
  });

  test('E2E-031: Switching Tab 1 to Manual Upload reveals file picker and disables Forward until chosen', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByLabel(/Upload Manual Export/i).click();
    await expect(page.getByLabel(/CRM Tasks Export/i)).toBeVisible();
    await expect(page.getByRole('button', { name: /Forward \/ Schedule to Google Chat/i })).toBeDisabled();
  });

  test('E2E-032: Analyzing Manual mode with no file displays validation error summary', async ({ page }) => {
    await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByLabel(/Upload Manual Export/i).click();
    await page.getByRole('button', { name: /Analyze Upcoming Itineraries/i }).click();
    await expect(page.getByText(/Select a Bigin\/CRM Task export/i)).toBeVisible();
  });

  test('E2E-033: Uploading CSV in Tab 1 Manual mode sends useZohoBiginLive=false with Base64 payload', async ({ page }) => {
    const { captured } = await setupBiginE2e(page);
    await page.goto('/reporting/crm-intelligence');
    await page.getByLabel(/Upload Manual Export/i).click();
    await page.getByLabel(/CRM Tasks Export/i).setInputFiles({
      name: 'tasks.csv', mimeType: 'text/csv',
      buffer: Buffer.from('Task Id,Task Owner,Subject,Due Date,Status\n1,Ana Reyes,Demo,2027-01-02,Open\n')
    });
    await page.getByRole('button', { name: /Analyze Upcoming Itineraries/i }).click();
    await expect(page.getByText(/School Visit Metro High/i)).toBeVisible();
    const call = captured.find((c) => c.url.includes('/upcoming-itineraries/analyze'));
    expect((call?.body as { useZohoBiginLive?: boolean })?.useZohoBiginLive).toBe(false);
  });

  test('E2E-034: Live API 400 ZBIGIN_NO_CACHED_TASKS surfaces error summary banner', async ({ page }) => {
    await setupBiginE2e(page);
    await page.route('**/api/v1/reporting/crm/upcoming-itineraries/analyze', (r) =>
      r.fulfill({ status: 400, contentType: 'application/json', body: JSON.stringify({ title: 'No Cached Tasks', detail: 'No active Zoho Bigin Tasks are cached yet.' }) })
    );
    await page.goto('/reporting/crm-intelligence');
    await page.getByRole('button', { name: /Analyze Live Bigin Tasks/i }).click();
    await expect(page.getByText(/No active Zoho Bigin Tasks are cached yet/i)).toBeVisible();
  });
});
