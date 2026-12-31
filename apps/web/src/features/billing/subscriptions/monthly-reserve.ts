import { formatCurrency } from '@/lib/utils/currency';
import type { SubscriptionDueSummaryDto } from './api/subscriptions.client';
import { CYCLE_MONTHS } from './billing-cycle';

export function monthlyReserve(items: readonly SubscriptionDueSummaryDto[]) {
  const totals = new Map<string, number>();
  for (const item of items) {
    const period = CYCLE_MONTHS[item.cycle];
    if (!period || item.subscriptionStatus !== 'Active') continue;
    const amount = Number(item.expectedAmount) / period;
    totals.set(item.currencyCode, (totals.get(item.currencyCode) ?? 0) + amount);
  }
  return Array.from(totals, ([code, value]) => formatCurrency(value, code)).join(' · ') || '—';
}
