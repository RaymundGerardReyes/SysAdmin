import { z } from 'zod';

export const USER_BUSINESS_ID_REGEX = /^USR-[A-Z0-9]{4,16}$/;
export const CREDENTIAL_VAULT_URI_REGEX = /^(dotenvx|vault|env):\/\/[A-Z0-9_\-/.]{3,128}$/;

const optionalVaultUriSchema = z
  .string()
  .trim()
  .refine(
    (val) => val.length === 0 || CREDENTIAL_VAULT_URI_REGEX.test(val),
    'Vault URI must match (dotenvx|vault|env)://[A-Z0-9_-/.]{3,128}.'
  );

export const createUserFormSchema = z.object({
  businessId: z
    .string()
    .trim()
    .toUpperCase()
    .regex(USER_BUSINESS_ID_REGEX, 'User ID must match USR-XXXX (4 to 16 uppercase alphanumerics).'),
  email: z.string().trim().email('Enter a valid workspace email address.'),
  displayName: z
    .string()
    .trim()
    .min(2, 'Display name must be at least 2 characters.')
    .max(120, 'Display name must be 120 characters or fewer.'),
  linkedEmployeeId: z.string().trim().optional().default(''),
  credentialVaultUri: optionalVaultUriSchema.optional().default('')
});

export const updateUserFormSchema = z.object({
  displayName: z
    .string()
    .trim()
    .min(2, 'Display name must be at least 2 characters.')
    .max(120, 'Display name must be 120 characters or fewer.'),
  linkedEmployeeId: z.string().trim().optional().default(''),
  credentialVaultUri: optionalVaultUriSchema.optional().default('')
});

export type CreateUserFormValues = z.infer<typeof createUserFormSchema>;
export type UpdateUserFormValues = z.infer<typeof updateUserFormSchema>;
