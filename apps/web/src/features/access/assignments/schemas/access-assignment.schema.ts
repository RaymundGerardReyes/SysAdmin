import { z } from 'zod';
import { auditReasonSchema, rowVersionSchema } from '@/lib/validation/common.schema';

export const grantAccessSchema = z.object({
  serviceAccountId: z.string().uuid('Select a valid service account from the list.'),
  employeeId: z.string().uuid('Select an active employee from the list.'),
  accessRole: z.string().trim().min(2, 'Specify the seat role (e.g., Member, Admin).').max(80)
});

export const removeAccessSchema = z.object({
  auditReason: auditReasonSchema,
  expectedRowVersion: rowVersionSchema
});