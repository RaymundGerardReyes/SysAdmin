import { defineConfig, devices } from '@playwright/test';

// Started by scripts/run-e2e-live.sh, which provides the temporary database, API and fake Zoho.
export default defineConfig({
  testDir: './tests/e2e/live',
  outputDir: './test-results/live',
  // Overview shows every bill, so the cases take turns.
  workers: 1,
  retries: 0,
  timeout: 45_000,
  expect: { timeout: 10_000 },
  reporter: 'list',
  use: { baseURL: process.env.E2E_WEB_URL, trace: 'retain-on-failure' },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }]
});
