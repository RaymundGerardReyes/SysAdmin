import { z } from 'zod';
import { auditReasonSchema, rowVersionSchema } from '@/lib/validation/common.schema';

export const safeRestoreFormSchema = z.object({
  targetVersionId: z.string().uuid('Select a valid historical version ID.'),
  expectedLiveRowVersion: rowVersionSchema,
  fieldMask: z
    .array(z.string().trim().min(1))
    .min(1, 'Select at least one restorable field before applying Safe Restore.'),
  auditReason: auditReasonSchema,
  acknowledgeConflicts: z.boolean()
});

export type SafeRestoreFormValues = z.infer<typeof safeRestoreFormSchema>;
