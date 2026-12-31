import type { BadgeTone } from '@/components/ui/badge';
import type { ApiSchema } from '@/types/openapi.generated';

export type PaymentDueItem = ApiSchema<'PaymentDueItemDto'>;

const days = (count: number) => `${count} ${count === 1 ? 'day' : 'days'}`;

export function dueLabel(daysUntilDue: number): string {
  if (daysUntilDue === 0) return 'Due today';
  return daysUntilDue > 0 ? `Due in ${days(daysUntilDue)}` : `${days(-daysUntilDue)} late`;
}

export function paymentAction(item: Pick<PaymentDueItem, 'subscriptionId' | 'nextAction'>): { label: string; href: string } {
  const page = `/billing/subscriptions/${encodeURIComponent(item.subscriptionId)}`;
  switch (item.nextAction) {
    case 'SetNextDueDate': return { label: 'Set next due date', href: page };
    case 'CompleteDetails': return { label: 'Complete details', href: `${page}#purchase-request-heading` };
    case 'ReviewRequest': return { label: 'Review failed request', href: `${page}#purchase-request-history` };
    default: return { label: 'Record payment', href: `${page}/payments` };
  }
}

const REQUEST_STATES: Record<string, { label: string; tone: BadgeTone }> = {
  Planned: { label: 'Waiting to send', tone: 'info' },
  Sending: { label: 'Sending', tone: 'info' },
  Checking: { label: 'Checking with Zoho', tone: 'warning' },
  Created: { label: 'Saved in Zoho, not submitted', tone: 'warning' },
  Submitted: { label: 'Submitted for approval', tone: 'success' },
  Held: { label: 'Needs your review', tone: 'warning' },
  Failed: { label: 'Refused by Zoho', tone: 'danger' },
  Cancelled: { label: 'Cancelled', tone: 'neutral' }
};

export const requestState = (status: string) => REQUEST_STATES[status] ?? { label: status, tone: 'neutral' as BadgeTone };
