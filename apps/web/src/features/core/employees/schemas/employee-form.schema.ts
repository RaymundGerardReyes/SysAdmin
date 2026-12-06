import { z } from 'zod';
import { auditReasonSchema, businessIdSchema, rowVersionSchema } from '@/lib/validation/common.schema';

/**
 * Mirrors server-side PersonName canonical derivation as a read-only preview.
 * derivedFullName is never submitted as a mutable request field.
 */
export function derivePreviewFullName(parts: {
  firstName: string;
  middleName?: string | null;
  lastName: string;
  suffix?: string | null;
}): string {
  return [parts.firstName, parts.middleName, parts.lastName, parts.suffix]
    .map((p) => (p ?? '').trim())
    .filter((p) => p.length > 0)
    .join(' ');
}

export const createEmployeeSchema = z
  .object({
    businessId: businessIdSchema('EMP'),
    firstName: z.string().trim().min(1, 'First name is required.').max(80),
    middleName: z.string().trim().max(80).optional().or(z.literal('')),
    lastName: z.string().trim().min(1, 'Last name is required.').max(80),
    suffix: z.string().trim().max(24).optional().or(z.literal('')),
    workEmail: z.string().trim().email('Provide a valid corporate work email.'),
    departmentId: z.string().trim().uuid('Select an active department UUID.'),
    jobTitle: z.string().trim().min(2, 'Job title is required.').max(120),
    startDate: z.string().regex(/^\d{4}-\d{2}-\d{2}$/, 'Use ISO date YYYY-MM-DD.'),
    endDate: z
      .string()
      .regex(/^\d{4}-\d{2}-\d{2}$/, 'Use ISO date YYYY-MM-DD.')
      .optional()
      .or(z.literal(''))
  })
  .refine((val) => !val.endDate || val.endDate >= val.startDate, {
    path: ['endDate'],
    message: 'Employment end date must be on or after the start date.'
  });

export const updateEmployeeStatusSchema = z.object({
  newStatus: z.number().int().min(0).max(3),
  endDate: z.string().nullable(),
  auditReason: auditReasonSchema,
  expectedRowVersion: rowVersionSchema
});

export type CreateEmployeeFormValues = z.infer<typeof createEmployeeSchema>;
