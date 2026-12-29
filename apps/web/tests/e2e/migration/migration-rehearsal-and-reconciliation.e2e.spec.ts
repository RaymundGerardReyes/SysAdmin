import { expect, test } from '@playwright/test';

const AUTH_COOKIE = {
  name: 'eq_session_id',
  value: 'e2e-session-01',
  domain: '127.0.0.1',
  path: '/'
};

test.describe('Migration Control Plane, Safety Gate & Reconciliation Scorecard', () => {
  test('runs Contract Safety Gate and executes a balanced dry-run migration rehearsal', async ({
    page
  }) => {
    await page.context().addCookies([AUTH_COOKIE]);

    await page.route('**/api/v1/migration/contracts/safety-gate', async (route) => {
      await route.fulfill({
        status: 200,
        contentType: 'application/json',
        body: JSON.stringify({
          contractKey: 'ThirdPartyCompactV2',
          sheetTabName: 'ThirdPartyServices',
          observedFingerprint: 'sha256-v2',
          expectedFingerprint: 'sha256-v2',
          status: 'Allowed',
          safetyVerdict: 'ALLOW',
          message: 'Schema contract matched ThirdPartyCompactV2.'
        })
      });
    });

    await page.route('**/api/v1/migration/rehearsals', async (route) => {
      if (route.request().method() === 'POST') {
        await route.fulfill({
          status: 200,
          contentType: 'application/json',
          body: JSON.stringify({
            runId: 'run-e2e-001',
            workbookId: 'eduquest-ops-master-v2',
            manifestHash: 'manifest-fnv1a-01',
            isDryRun: true,
            sourceRowCount: 10,
            stagedValidCount: 10,
            quarantinedExceptionCount: 0,
            skippedEmptyCount: 0,
            unresolvedBlockingCount: 0,
            isCountEquationBalanced: true,
            status: 'Passed',
            summaryNotes: 'Count equation balanced with zero blocking exceptions.',
            startedAtUtc: '2026-11-28T00:00:00Z',
            completedAtUtc: '2026-11-28T00:00:01Z'
          })
        });
        return;
      }
      await route.continue();
    });

    await page.goto('/migration');
    await expect(page.getByRole('heading', { level: 1, name: 'Data migration' })).toBeVisible();

    await page.getByText('Migration tools', { exact: false }).first().click();
    const rehearsalForm = page.locator('form').filter({ has: page.getByRole('button', { name: /Execute Migration Rehearsal/i }) });
    await rehearsalForm.getByLabel(/Workbook ID/i).fill('eduquest-ops-master-v2');
    await rehearsalForm.getByLabel(/Manifest Hash/i).fill('sha256-rehearsal-manifest');
    await rehearsalForm.getByLabel(/Source Row Count/i).fill('10');
    await rehearsalForm.getByLabel(/Staged Valid Count/i).fill('10');
    await rehearsalForm.getByLabel(/Quarantined Row Count/i).fill('0');
    await rehearsalForm.getByLabel(/Skipped Empty Row Count/i).fill('0');
    await rehearsalForm.getByLabel('Safety Gate Sheet Tab').fill('ThirdPartyServices');
    await rehearsalForm.getByLabel('Safety Gate Observed Headers (comma-separated)').fill('ServiceBusinessId,ServiceName');
    await page.getByRole('button', { name: /1\. Run Contract Safety Gate/i }).click();
    await expect(page.getByText(/Contract Safety Gate: ALLOW \(ThirdPartyCompactV2\)/i)).toBeVisible();

    await page.getByRole('button', { name: /2\. Execute Migration Rehearsal/i }).click();
    await expect(page.getByText(/Rehearsal Passed: run-e2e-001/i)).toBeVisible();

    await page.getByRole('link', { name: /Data Quality Exception Queue/i }).click();
    await expect(page.getByRole('heading', { name: /Data Quality Exception Queue/i })).toBeVisible();
  });
});
