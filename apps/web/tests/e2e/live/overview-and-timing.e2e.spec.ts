import { billRow, dateIn, details, editDetails, expect, openBill, panel, recordPayment, REMINDER, test } from './support';

test('E01 shows a bill due in 5 days with its name, amount and date', async ({ page, world }) => {
  const bill = await world.addBill({ due: 5 });
  await page.goto('/overview');
  const row = billRow(page, bill);
  await expect(row).toContainText(bill.service);
  await expect(row).toContainText('₱11,269.44');
  await expect(row).toContainText(dateIn(5));
  await expect(row).toContainText('Due in 5 days');
});

test('E02 shows a bill that is due today', async ({ page, world }) => {
  const bill = await world.addBill({ due: 0 });
  await page.goto('/overview');
  await expect(billRow(page, bill)).toContainText('Due today');
});

test('E03 shows a late bill first, with the days late', async ({ page, world }) => {
  await world.addBill({ due: 1 });
  const late = await world.addBill({ due: -3 });
  await page.goto('/overview');
  const first = panel(page).getByRole('row').nth(1);
  await expect(first).toContainText(late.businessId);
  await expect(first).toContainText('3 days late');
});

test('E04 says clearly when nothing needs payment', async ({ page, world }) => {
  await world.addBill({ due: 40 });
  await page.goto('/overview');
  await expect(panel(page)).toContainText('Nothing needs payment right now.');
  await expect(panel(page)).not.toContainText('Total to pay');
});

test('E05 keeps PHP and USD totals apart', async ({ page, world }) => {
  await world.addBill({ amount: 1000 });
  await world.addBill({ amount: 500.5 });
  await world.addBill({ amount: 20, currency: 'USD' });
  await page.goto('/overview');
  await expect(panel(page)).toContainText(/Total to pay: ₱1,500\.50 \+ (US)?\$20\.00/);
});

test('E06 a longer reminder brings a bill onto Overview', async ({ page, world }) => {
  const bill = await world.addBill({ due: 15, reminder: 7 });
  await page.goto('/overview');
  await expect(panel(page)).toBeVisible();
  await expect(billRow(page, bill)).toHaveCount(0);
  await openBill(page, bill);
  await editDetails(page, () => page.getByLabel(REMINDER).fill('20'));
  await expect(details(page)).toContainText('20 days before the due date');
  await page.goto('/overview');
  await expect(billRow(page, bill)).toContainText('Due in 15 days');
});

test('E07 a shorter reminder takes it off again', async ({ page, world }) => {
  const bill = await world.addBill({ due: 15, reminder: 20 });
  await page.goto('/overview');
  await expect(billRow(page, bill)).toBeVisible();
  await openBill(page, bill);
  await editDetails(page, () => page.getByLabel(REMINDER).fill('3'));
  await expect(details(page)).toContainText('3 days before the due date');
  await page.goto('/overview');
  await expect(panel(page)).toBeVisible();
  await expect(billRow(page, bill)).toHaveCount(0);
});

test('E08 Overview follows the rule edited in Notifications', async ({ page, world }) => {
  const bill = await world.addBill({ due: 25 });
  const saveRule = async (days: string) => {
    await page.goto('/notifications/rules');
    await page.getByLabel('Lead Days').fill(days);
    await page.getByRole('button', { name: 'Save Notification Rule' }).click();
    await expect(page.getByRole('row').filter({ hasText: 'BILLING_DUE_7D' })).toContainText(days);
  };
  await saveRule('30');
  await page.goto('/overview');
  await expect(billRow(page, bill)).toContainText('Due in 25 days');
  await saveRule('7');
  await page.goto('/overview');
  await expect(panel(page)).toBeVisible();
  await expect(billRow(page, bill)).toHaveCount(0);
});

test('E09 refuses 91 days and saves nothing', async ({ page, world }) => {
  const bill = await world.addBill({ reminder: 10 });
  await openBill(page, bill);
  await editDetails(page, () => page.getByLabel(REMINDER).fill('91'));
  await expect(page.getByRole('dialog').getByRole('alert')).toContainText('whole number from 0 to 90');
  await page.reload();
  await expect(details(page)).toContainText('10 days before the due date');
});

test('E10 Record payment opens the right subscription', async ({ page, world }) => {
  await world.addBill();
  const bill = await world.addBill();
  await page.goto('/overview');
  await billRow(page, bill).getByRole('link', { name: `Record payment for ${bill.service}` }).click();
  await expect(page).toHaveURL(new RegExp(`${bill.id}/payments$`));
  await expect(page.getByRole('heading', { level: 1 })).toHaveText(bill.service);
});

test('E11 paying with the next date ticked clears the bill', async ({ page, world }) => {
  const bill = await world.addBill();
  await page.goto(`/billing/subscriptions/${bill.id}/payments`);
  await recordPayment(page, true);
  await page.goto('/overview');
  await expect(panel(page)).toContainText('Nothing needs payment right now.');
  await expect(billRow(page, bill)).toHaveCount(0);
});

test('E12 paying without the tick asks for the next date', async ({ page, world }) => {
  const bill = await world.addBill();
  await page.goto(`/billing/subscriptions/${bill.id}/payments`);
  await recordPayment(page, false);
  await page.goto('/overview');
  await expect(billRow(page, bill)).toContainText('Paid. Set the next due date');
  await billRow(page, bill).getByRole('link', { name: /Set next due date/ }).click();
  await page.getByRole('button', { name: 'Set Due Date' }).click();
  await page.getByRole('dialog').getByLabel(/Verified Next Due Date/).fill(dateIn(35));
  await page.getByRole('dialog').getByRole('button', { name: 'Confirm Verified Due Date' }).click();
  await expect(page.getByText(`Next due date set to ${dateIn(35)}.`)).toBeVisible();
  await page.goto('/overview');
  await expect(panel(page)).toContainText('Nothing needs payment right now.');
});

test('E13 voiding the payment returns the bill to Overview', async ({ page, world }) => {
  const bill = await world.addBill();
  await page.goto(`/billing/subscriptions/${bill.id}/payments`);
  await recordPayment(page, false);
  await page.getByRole('button', { name: /Post compensating void/ }).click();
  await page.getByLabel(/Compensating Entry ID/).fill(`PAY-V${Date.now()}`);
  await page.getByLabel(/Audit Reason/).fill('Recorded against the wrong bill');
  await page.getByRole('button', { name: 'Append Compensating Void' }).click();
  await expect(page.getByRole('dialog')).toBeHidden();
  await page.goto('/overview');
  await expect(billRow(page, bill)).toContainText('Due in 5 days');
  await expect(panel(page)).toContainText('Total to pay: ₱11,269.44');
});
