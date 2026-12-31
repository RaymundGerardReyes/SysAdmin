import { billRow, details, editDetails, expect, openBill, requestRow, test } from './support';

test('E14 Complete details leads to the missing fields', async ({ page, world }) => {
  const bill = await world.addBill({ automatic: true, supplier: null, category: null });
  await page.goto('/overview');
  await billRow(page, bill).getByRole('link', { name: /Complete details/ }).click();
  await expect(page).toHaveURL(/#purchase-request-heading$/);
  await expect(details(page)).toContainText('Enter the Zoho category.');
  await expect(details(page)).toContainText('Enter the supplier name.');
});

test('E15 saving supplier and category clears the missing list', async ({ page, world }) => {
  const bill = await world.addBill({ supplier: null, category: null });
  await openBill(page, bill);
  await editDetails(page, async () => {
    await page.getByLabel('Zoho category').fill('SP-001');
    await page.getByLabel('Supplier name').fill('Zoho Corporation');
  });
  await expect(details(page)).toContainText('Ready');
  await expect(details(page)).not.toContainText('Still needed');
  await expect(details(page)).toContainText('Zoho Corporation');
});

test('E16 the renewal PDF holds the right reference', async ({ page, world }) => {
  const bill = await world.addBill();
  await openBill(page, bill);
  const link = details(page).getByRole('link', { name: 'Open renewal PDF' });
  await expect(link).toHaveAttribute('target', '_blank');
  const answer = await page.request.get((await link.getAttribute('href'))!);
  const pdf = (await answer.body()).toString('latin1');
  expect(answer.headers()['content-disposition']).toContain(`${bill.reference}-renewal-summary.pdf`);
  expect(pdf.startsWith('%PDF-')).toBe(true);
  expect(pdf).toContain(`Subscription renewal summary ${bill.reference}`);
});

test('E17 turning automatic on ends in Submitted with a Zoho number', async ({ page, world }) => {
  const bill = await world.addBill();
  await openBill(page, bill);
  await editDetails(page, () => page.getByLabel('Create requests automatically').check());
  await expect(page.getByRole('dialog')).toBeHidden();
  await world.waitForStatus(bill, 'Submitted');
  await details(page).getByRole('button', { name: 'Refresh status' }).click();
  await expect(requestRow(page)).toContainText('Submitted for approval');
  await expect(requestRow(page)).toContainText(/PR-\d+/);
});

test('E18 Zoho received one request with a readable PDF', async ({ world }) => {
  const bill = await world.addBill({ automatic: true });
  await world.waitForStatus(bill, 'Submitted');
  const { records } = await world.zoho(bill);
  expect(records).toHaveLength(1);
  expect(records[0]).toMatchObject({ status: 'submitted', line_items: [{ name: `${bill.service}, Premier`, price: 11269.44 }] });
  const pdf = await world.zohoPdf(records[0].purchase_request_id);
  expect(pdf.startsWith('%PDF-')).toBe(true);
  expect(pdf.trimEnd().endsWith('%%EOF')).toBe(true);
  expect(pdf).toContain(bill.reference);
});

test('E19 automatic off sends nothing after several sweeps', async ({ page, world }) => {
  const off = await world.addBill({ automatic: false });
  // Two more bills finishing one after the other prove that full sweeps ran in the meantime.
  for (let i = 0; i < 2; i++) await world.waitForStatus(await world.addBill({ automatic: true }), 'Submitted');
  expect(await world.zoho(off)).toEqual({ records: [], calls: [] });
  await openBill(page, off);
  await expect(details(page)).toContainText('No purchase requests yet.');
});

test('E20 a refusal shows its reason on the page and on Overview', async ({ page, world }) => {
  const bill = await world.addBill({ automatic: true, mode: 'reject' });
  await world.waitForStatus(bill, 'Failed');
  await page.goto('/overview');
  await expect(billRow(page, bill)).toContainText('Refused by Zoho');
  await expect(billRow(page, bill)).toContainText('Category is inactive.');
  await billRow(page, bill).getByRole('link', { name: /Review failed request/ }).click();
  await expect(requestRow(page)).toContainText('Category is inactive.');
});

test('E21 fixing the details and pressing Retry submits it', async ({ page, world }) => {
  const bill = await world.addBill({ automatic: true, category: 'Unknown' });
  await world.waitForStatus(bill, 'Failed');
  await openBill(page, bill);
  await expect(requestRow(page)).toContainText('not known in Zoho');
  await editDetails(page, () => page.getByLabel('Zoho category').fill('SP-001'));
  await expect(page.getByRole('dialog')).toBeHidden();
  await requestRow(page).getByRole('button', { name: /^Retry/ }).click();
  await world.waitForStatus(bill, 'Submitted');
  expect((await world.zoho(bill)).records).toHaveLength(1);
});

test('E22 a lost answer still leaves only one request in Zoho', async ({ page, world }) => {
  const bill = await world.addBill({ automatic: true, mode: 'lose-answer' });
  await world.waitForStatus(bill, 'Submitted');
  const { records, calls } = await world.zoho(bill);
  expect(records).toHaveLength(1);
  expect(calls.filter((call) => call === 'create')).toHaveLength(1);
  await openBill(page, bill);
  await expect(requestRow(page)).toContainText('Submitted for approval');
});

test('E23 Zoho down is held for review, then Retry works', async ({ page, world }) => {
  const bill = await world.addBill({ automatic: true, mode: 'down' });
  await world.waitForStatus(bill, 'Held');
  await world.setZoho(bill, null);
  await openBill(page, bill);
  await expect(requestRow(page)).toContainText('Needs your review');
  await requestRow(page).getByRole('button', { name: /^Retry/ }).click();
  await world.waitForStatus(bill, 'Submitted');
  expect((await world.zoho(bill)).records).toHaveLength(1);
});

test('E24 double-clicking Retry sends one request', async ({ page, world }) => {
  const bill = await world.addBill({ automatic: true, mode: 'reject' });
  await world.waitForStatus(bill, 'Failed');
  await world.setZoho(bill, null);
  await openBill(page, bill);
  let retries = 0;
  page.on('request', (request) => { if (request.url().endsWith('/retry')) retries++; });
  await requestRow(page).getByRole('button', { name: /^Retry/ }).dblclick();
  await world.waitForStatus(bill, 'Submitted');
  expect(retries).toBe(1);
  expect((await world.zoho(bill)).records).toHaveLength(1);
});

test('E25 refreshing while it is being sent never sends it twice', async ({ page, world }) => {
  const bill = await world.addBill({ automatic: true, mode: 'slow' });
  await world.waitForStatus(bill, 'Sending');
  await openBill(page, bill);
  await expect(requestRow(page)).toContainText('Sending');
  await page.reload();
  await page.reload();
  await world.waitForStatus(bill, 'Submitted');
  await page.reload();
  await expect(requestRow(page)).toHaveCount(1);
  await expect(requestRow(page)).toContainText('Submitted for approval');
  expect((await world.zoho(bill)).records).toHaveLength(1);
});
