import { z } from 'zod';

const VAULT_REF_PATTERN = /^(dotenvx|vault|env):\/\/[A-Z0-9_\-/.]{3,128}$/;

export const createServiceAccountSchema = z.object({
  serviceId: z.string().trim().uuid('Provide a valid Service UUID.'),
  accountIdentifier: z.string().trim().min(3, 'Account identifier is required.').max(160),
  displayLabel: z.string().trim().min(2, 'Display label is required.').max(120),
  isSharedAccount: z.boolean(),
  credentialVaultRef: z
    .string()
    .trim()
    .regex(VAULT_REF_PATTERN, 'Use vault://, dotenvx://, or env:// uppercase reference (never raw secrets).')
    .optional()
    .or(z.literal(''))
});

export type CreateServiceAccountFormValues = z.infer<typeof createServiceAccountSchema>;
