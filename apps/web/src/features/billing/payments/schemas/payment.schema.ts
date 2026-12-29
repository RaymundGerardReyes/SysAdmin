import { z } from 'zod';
import { auditReasonSchema, businessIdSchema } from '@/lib/validation/common.schema';

export const recordPaymentSchema = z
  .object({
    subscriptionId: z.string().uuid(),
    amount: z.number().finite().multipleOf(0.01, 'Enter up to two decimal places.').positive('Payment amount must be strictly greater than zero.'),
    currencyCode: z.string().trim().length(3, 'Use 3-letter ISO currency code.'),
    periodStartDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Use YYYY-MM-DD.'),
    periodEndDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Use YYYY-MM-DD.'),
    paidOnDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Use YYYY-MM-DD.'),
    paymentMethod: z.string().trim().min(2, 'Specify payment method.').max(60),
    referenceNumber: z.string().trim().max(120).optional().or(z.literal(''))
  })
  .refine((v) => v.periodEndDate >= v.periodStartDate, {
    path: ['periodEndDate'],
    message: 'Billing period end date must be on or after start date.'
  });

export const voidPaymentSchema = z.object({
  voidBusinessId: businessIdSchema('PAY'),
  auditReason: auditReasonSchema
});
