import { z } from 'zod';
import { auditReasonSchema, rowVersionSchema } from '@/lib/validation/common.schema';

export const grantAccessSchema = z.object({
  serviceAccountId: z.string().uuid('Select a valid service account from the list.'),
  employeeIds: z
    .array(z.string().uuid('Select an active employee from the list.'))
    .min(1, 'Add at least one active employee from the list.'),
  accessRole: z.string().trim().min(2, 'Enter the role (e.g., Member, Admin).').max(80)
});

export const removeAccessSchema = z.object({
  auditReason: auditReasonSchema,
  expectedRowVersion: rowVersionSchema
});