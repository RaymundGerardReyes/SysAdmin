import { formatCurrency } from '@/lib/utils/currency';
import type { SubscriptionDueSummaryDto } from './api/subscriptions.client';

const months: Record<string, number> = { Monthly: 1, Quarterly: 3, Annual: 12 };

export function monthlyReserve(items: readonly SubscriptionDueSummaryDto[]) {
  const totals = new Map<string, number>();
  for (const item of items) {
    const period = months[item.cycle];
    if (!period || item.subscriptionStatus !== 'Active') continue;
    const amount = Number(item.expectedAmount) / period;
    totals.set(item.currencyCode, (totals.get(item.currencyCode) ?? 0) + amount);
  }
  return Array.from(totals, ([code, value]) => formatCurrency(value, code)).join(' · ') || '—';
}
