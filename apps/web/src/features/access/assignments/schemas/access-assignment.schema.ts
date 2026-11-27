import { z } from 'zod';
import { auditReasonSchema, rowVersionSchema } from '@/lib/validation/common.schema';

export const grantAccessSchema = z.object({
  serviceAccountId: z.string().uuid('Select a valid Service Account UUID.'),
  employeeId: z.string().uuid('Select an active Employee UUID.'),
  accessRole: z.string().trim().min(2, 'Specify the seat role (e.g., Member, Admin).').max(80)
});

export const removeAccessSchema = z.object({
  auditReason: auditReasonSchema,
  expectedRowVersion: rowVersionSchema
});
