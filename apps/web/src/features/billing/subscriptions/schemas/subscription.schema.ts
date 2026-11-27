import { z } from 'zod';
import { businessIdSchema, rowVersionSchema } from '@/lib/validation/common.schema';

export const createSubscriptionSchema = z.object({
  businessId: businessIdSchema('SUB'),
  serviceId: z.string().uuid('Select a valid Service UUID.'),
  planName: z.string().trim().min(2, 'Plan name is required.').max(120),
  cycle: z.number().int().min(0).max(3),
  expectedAmount: z.number().nonnegative('Expected amount must be zero or positive.'),
  currencyCode: z.string().trim().length(3, 'Use 3-letter ISO currency code (e.g., PHP, USD).')
});

export const verifyDueDateSchema = z.object({
  verifiedNextDueDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Use ISO date YYYY-MM-DD.'),
  verificationStatus: z.number().int().min(0).max(3),
  verificationNotes: z.string().trim().max(500).nullable(),
  expectedRowVersion: rowVersionSchema
});
