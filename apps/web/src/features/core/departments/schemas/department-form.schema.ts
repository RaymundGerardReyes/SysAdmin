import { z } from 'zod';
import { businessIdSchema, rowVersionSchema } from '@/lib/validation/common.schema';

export const createDepartmentSchema = z.object({
  businessId: businessIdSchema('DEPT'),
  name: z
    .string()
    .trim()
    .min(2, 'Department name must be at least 2 characters.')
    .max(120, 'Department name must be 120 characters or fewer.'),
  description: z
    .string()
    .trim()
    .max(500, 'Description must be 500 characters or fewer.')
    .optional()
    .or(z.literal('')),
  parentDepartmentId: z.string().uuid().optional().or(z.literal(''))
});

export const updateDepartmentSchema = z.object({
  name: z.string().trim().min(2, 'Department name must be at least 2 characters.').max(120),
  description: z.string().trim().max(500).nullable(),
  status: z.number().int().min(0).max(2),
  parentDepartmentId: z.string().uuid().nullable(),
  expectedRowVersion: rowVersionSchema
});

export type CreateDepartmentFormValues = z.infer<typeof createDepartmentSchema>;
export type UpdateDepartmentFormValues = z.infer<typeof updateDepartmentSchema>;
