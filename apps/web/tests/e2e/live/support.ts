import { randomUUID } from 'node:crypto';
import { expect, test as base, type APIRequestContext, type BrowserContext, type Page } from '@playwright/test';

const need = (name: string) => {
  const value = process.env[name];
  if (!value) throw new Error(`${name} is missing. Run scripts/run-e2e-live.sh.`);
  return value;
};

export const API = need('E2E_API_URL');
const ZOHO = need('E2E_ZOHO_URL');
const SESSIONS = {
  admin: need('E2E_ADMIN_SESSION'), reader: need('E2E_READER_SESSION'), outsider: need('E2E_OUTSIDER_SESSION')
};

/** A date in Manila, so many days from today. */
export function dateIn(days: number): string {
  const today = new Intl.DateTimeFormat('en-CA', { timeZone: 'Asia/Manila' }).format(new Date());
  const date = new Date(`${today}T00:00:00Z`);
  date.setUTCDate(date.getUTCDate() + days);
  return date.toISOString().slice(0, 10);
}

export type ZohoMode = 'reject' | 'slow' | 'down' | 'lose-answer' | null;
export interface Bill { id: string; businessId: string; service: string; reference: string }
export interface BillOptions {
  due?: number; amount?: number; currency?: string; service?: string; reminder?: number | null;
  automatic?: boolean; category?: string | null; supplier?: string | null; mode?: ZohoMode;
}
interface ZohoRecord {
  purchase_request_id: string; purchase_request_number: string; reference_number: string; status: string;
  line_items: { name: string; price: number }[];
}

export class World {
  private count = 0;
  constructor(private readonly request: APIRequestContext) {}

  async call<T>(method: string, path: string, data?: unknown): Promise<T> {
    const response = await this.request.fetch(API + path, {
      method, data, headers: { 'X-EduQuest-Session-Id': SESSIONS.admin, 'Idempotency-Key': `e2e-${randomUUID()}` }
    });
    expect(response.ok(), `${method} ${path}: ${response.status()} ${await response.text()}`).toBe(true);
    return response.json() as Promise<T>;
  }

  /** Overview shows every active bill, so each case starts with none. */
  async clearBills() {
    const all = await this.call<{ id: string; subscriptionStatus: string; rowVersion: number }[]>('GET', '/api/v1/billing/subscriptions/due-summary');
    for (const bill of all.filter((item) => item.subscriptionStatus === 'Active')) {
      await this.call('POST', `/api/v1/billing/subscriptions/${bill.id}/status`,
        { newStatus: 3, expectedRowVersion: bill.rowVersion, auditReason: 'End-to-end case finished' });
    }
  }

  async addBill(options: BillOptions = {}): Promise<Bill> {
    const { due = 5, amount = 11269.44, currency = 'PHP', reminder = null, automatic = false, category = 'SP-001', supplier = 'Zoho', mode } = options;
    const name = options.service ?? `Service ${++this.count} ${randomUUID().slice(0, 6)}`;
    const service = await this.call<{ id: string }>('POST', '/api/v1/access/services', { name, category: 'CRM', providerVendor: 'Zoho' });
    const created = await this.call<{ id: string; businessId: string }>('POST', '/api/v1/billing/subscriptions',
      { serviceId: service.id, planName: 'Premier', cycle: 1, expectedAmount: amount, currencyCode: currency });
    const bill = { ...created, service: name, reference: `EQ-${created.businessId}-${dateIn(due).slice(0, 7)}` };
    if (mode) await this.setZoho(bill, mode);
    await this.setDueDate(bill, dateIn(due));
    await this.saveDetails(bill, { reminder, automatic, category, supplier });
    return bill;
  }

  async setDueDate(bill: Bill, verifiedNextDueDate: string) {
    const { rowVersion } = await this.call<{ rowVersion: number }>('GET', `/api/v1/billing/subscriptions/${bill.id}`);
    await this.call('POST', `/api/v1/billing/subscriptions/${bill.id}/verify-due`,
      { verifiedNextDueDate, verificationStatus: 1, expectedRowVersion: rowVersion });
  }

  async saveDetails(bill: Bill, { reminder = null, automatic = false, category = 'SP-001', supplier = 'Zoho' }: BillOptions) {
    const url = `/api/v1/billing/subscriptions/${bill.id}/purchase-request`;
    const { rowVersion } = await this.call<{ rowVersion: number }>('GET', url);
    await this.call('PUT', url, {
      categoryName: category, supplierName: supplier, vatStatus: 2, reminderDays: reminder, requestDays: null,
      createAutomatically: automatic, expectedRowVersion: rowVersion
    });
  }

  async statusOf(bill: Bill): Promise<string | undefined> {
    const requests = await this.call<{ status: string }[]>('GET', `/api/v1/billing/subscriptions/${bill.id}/purchase-requests`);
    return requests[0]?.status;
  }

  async waitForStatus(bill: Bill, status: string) {
    await expect.poll(() => this.statusOf(bill), { timeout: 30_000 }).toBe(status);
  }

  async setZoho(bill: Bill, mode: ZohoMode) {
    await this.request.post(`${ZOHO}/control/modes`, { data: { reference: bill.reference, mode } });
  }

  async zoho(bill: Bill): Promise<{ records: ZohoRecord[]; calls: string[] }> {
    const state = await (await this.request.get(`${ZOHO}/control/state`)).json() as
      { records: ZohoRecord[]; calls: { call: string; reference: string }[] };
    return {
      records: state.records.filter((record) => record.reference_number === bill.reference),
      calls: state.calls.filter((entry) => entry.reference === bill.reference).map((entry) => entry.call)
    };
  }

  async zohoPdf(id: string): Promise<string> {
    return (await (await this.request.get(`${ZOHO}/control/pdf/${id}`)).body()).toString('latin1');
  }
}

export async function signIn(context: BrowserContext, who: keyof typeof SESSIONS) {
  await context.addCookies([{ name: 'eq_session_id', value: SESSIONS[who], url: need('E2E_WEB_URL'), httpOnly: true, sameSite: 'Lax' }]);
}

export const test = base.extend<{ world: World }>({
  world: async ({ request, context }, use) => {
    const world = new World(request);
    await world.clearBills();
    await signIn(context, 'admin');
    await use(world);
  }
});

export { expect };

export const panel = (page: Page) => page.getByRole('region', { name: 'Needs payment', exact: true });
export const billRow = (page: Page, bill: Bill) => panel(page).getByRole('row').filter({ hasText: bill.businessId });
export const openBill = (page: Page, bill: Bill) => page.goto(`/billing/subscriptions/${bill.id}`);
export const details = (page: Page) => page.getByRole('region', { name: 'Purchase request details' });
export const requestRow = (page: Page) => details(page).getByRole('row').filter({ hasText: 'PRQ-' });
export const REMINDER = 'Remind me this many days before';

export async function editDetails(page: Page, change: () => Promise<unknown>) {
  await details(page).getByRole('button', { name: 'Edit details' }).click();
  await change();
  await page.getByRole('button', { name: 'Save details' }).click();
}

export async function recordPayment(page: Page, withNextDate: boolean) {
  await page.getByRole('button', { name: 'Record Payment' }).click();
  const dialog = page.getByRole('dialog');
  await dialog.getByLabel(/^Amount/).fill('11269.44');
  await dialog.getByLabel(/Period Start/).fill(dateIn(5));
  await dialog.getByLabel(/Period End/).fill(dateIn(34));
  await dialog.getByLabel(/Paid On Date/).fill(dateIn(0));
  await dialog.getByLabel(/Payment Method/).fill('Card');
  if (withNextDate) await dialog.getByRole('checkbox').check();
  await dialog.getByRole('button', { name: 'Review payment' }).click();
  await dialog.getByRole('button', { name: 'Confirm payment' }).click();
  await expect(dialog).toBeHidden();
}
