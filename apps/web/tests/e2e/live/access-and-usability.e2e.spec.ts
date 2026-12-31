import { billRow, details, editDetails, expect, openBill, panel, REMINDER, requestRow, signIn, test } from './support';

test('E26 the second of two tabs gets a clear conflict message', async ({ page, context, world }) => {
  const bill = await world.addBill();
  const other = await context.newPage();
  await openBill(page, bill);
  await openBill(other, bill);
  await editDetails(page, () => page.getByLabel(REMINDER).fill('12'));
  await expect(details(page)).toContainText('12 days before the due date');
  await editDetails(other, () => other.getByLabel(REMINDER).fill('30'));
  await expect(other.getByRole('dialog')).toContainText(/changed|conflict|reload/i);
  await page.reload();
  await expect(details(page)).toContainText('12 days before the due date');
});

test('E27 a read-only user sees the details without Edit or Retry', async ({ page, context, world }) => {
  const bill = await world.addBill({ automatic: true, mode: 'reject' });
  await world.waitForStatus(bill, 'Failed');
  await signIn(context, 'reader');
  await openBill(page, bill);
  await expect(details(page)).toContainText('SP-001');
  await expect(requestRow(page)).toContainText('Refused by Zoho');
  await expect(details(page).getByRole('button', { name: 'Edit details' })).toHaveCount(0);
  await expect(details(page).getByRole('button', { name: /^Retry/ })).toHaveCount(0);
});

test('E28 a user without billing access sees no payment panel', async ({ page, context, world }) => {
  const bill = await world.addBill();
  await signIn(context, 'outsider');
  await page.goto('/overview');
  await expect(page.getByRole('heading', { level: 1 })).toBeVisible();
  await expect(panel(page)).toHaveCount(0);
  await expect(page.getByText(bill.service)).toHaveCount(0);
});

test('E29 fits a phone without sideways scrolling', async ({ page, world }) => {
  const bill = await world.addBill({ service: 'International Learning Platform and Collaboration Suite', amount: 1234567.89 });
  await page.setViewportSize({ width: 375, height: 812 });
  const overflow = (selector: string) => page.locator(selector).evaluate((el) => el.scrollWidth - el.clientWidth);
  await page.goto('/overview');
  await expect(billRow(page, bill)).toContainText('₱1,234,567.89');
  expect(await overflow('html')).toBeLessThanOrEqual(0);
  expect(await panel(page).locator('.table-wrapper').evaluate((el) => el.scrollWidth - el.clientWidth)).toBeLessThanOrEqual(0);
  await openBill(page, bill);
  await details(page).getByRole('button', { name: 'Edit details' }).click();
  await expect(page.getByLabel(REMINDER)).toBeVisible();
  expect(await overflow('html')).toBeLessThanOrEqual(0);
  expect(await overflow('dialog[open]')).toBeLessThanOrEqual(0);
});

test('E30 works with the keyboard only, and focus returns', async ({ page, world }) => {
  const bill = await world.addBill({ automatic: true, supplier: null });
  await page.goto('/overview');
  const tabTo = async (name: RegExp) => {
    for (let i = 0; i < 120; i++) {
      await page.keyboard.press('Tab');
      const label = await page.evaluate(() => document.activeElement?.getAttribute('aria-label') ?? document.activeElement?.textContent ?? '');
      if (name.test(label)) return;
    }
    throw new Error(`Tab never reached ${name}`);
  };
  await tabTo(/^Complete details for/);
  await page.keyboard.press('Enter');
  await expect(details(page)).toBeVisible();
  await tabTo(/^Edit details$/);
  await page.keyboard.press('Enter');
  await expect(page.getByRole('dialog')).toBeVisible();
  await page.getByLabel('Supplier name').focus();
  await page.keyboard.press('ControlOrMeta+A');
  await page.keyboard.type('Zoho Corporation');
  await page.keyboard.press('Enter');
  await expect(page.getByRole('dialog')).toBeHidden();
  await expect(details(page)).toContainText('Zoho Corporation');
  await expect(details(page).getByRole('button', { name: 'Edit details' })).toBeFocused();
  await world.waitForStatus(bill, 'Submitted');
});
