import { z } from 'zod';
import { businessIdSchema } from '@/lib/validation/common.schema';

export const createServiceSchema = z.object({
  businessId: businessIdSchema('SVC'),
  name: z.string().trim().min(2, 'Service name must be at least 2 characters.').max(120),
  category: z.string().trim().min(2, 'Category is required.').max(80),
  providerVendor: z.string().trim().max(120).optional().or(z.literal('')),
  portalUrl: z.string().trim().url('Provide a valid https:// portal URL.').optional().or(z.literal('')),
  notes: z.string().trim().max(500).optional().or(z.literal(''))
});

export type CreateServiceFormValues = z.infer<typeof createServiceSchema>;
