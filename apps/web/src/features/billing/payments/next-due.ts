import { ApiClientError } from '@/lib/api/browser-client';
import {
  updateSubscription,
  updateVerifiedNextDue,
  type BillingCycle,
  type SubscriptionDueSummaryDto
} from '../subscriptions/api/subscriptions.client';
import { CYCLE_TO_CODE } from '../subscriptions/billing-cycle';

export interface NextDueDraft {
  readonly confirmed: boolean;
  readonly date: string;
  readonly amount: string;
}

export function nextDueError(subscription: SubscriptionDueSummaryDto, draft: NextDueDraft): string | null {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(draft.date)) return 'Enter the next due date.';
  if (subscription.verifiedNextDueDate && draft.date <= subscription.verifiedNextDueDate) {
    return `The next due date must be after the current one, ${subscription.verifiedNextDueDate}.`;
  }
  return Number(draft.amount) > 0 ? null : 'Enter the expected charge for the next bill.';
}

/** Runs after the payment is recorded. Returns the latest known subscription even when a step fails. */
export async function saveNextDue(
  subscription: SubscriptionDueSummaryDto,
  draft: NextDueDraft,
  paymentBusinessId: string
): Promise<{ subscription: SubscriptionDueSummaryDto; error: string | null }> {
  let latest = subscription;
  try {
    const amount = Number(draft.amount);
    if (amount !== Number(subscription.expectedAmount)) {
      const updated = await updateSubscription(subscription.id, {
        planName: subscription.planName,
        cycle: Number(CYCLE_TO_CODE[subscription.cycle]) as BillingCycle,
        expectedAmount: amount,
        currencyCode: subscription.currencyCode,
        expectedRowVersion: Number(subscription.rowVersion)
      });
      latest = { ...latest, expectedAmount: updated.expectedAmount, rowVersion: updated.rowVersion };
    }
    const verified = await updateVerifiedNextDue(subscription.id, {
      verifiedNextDueDate: draft.date,
      verificationStatus: 1,
      verificationNotes: `Confirmed when payment ${paymentBusinessId} was recorded.`,
      expectedRowVersion: Number(latest.rowVersion)
    });
    return {
      subscription: {
        ...latest,
        verifiedNextDueDate: verified.verifiedNextDueDate,
        verificationStatus: verified.verificationStatus,
        calculatedDueStatus: verified.calculatedDueStatus,
        rowVersion: verified.rowVersion
      },
      error: null
    };
  } catch (err) {
    return {
      subscription: latest,
      error: err instanceof ApiClientError ? err.translated.summary : 'The connection was interrupted.'
    };
  }
}
