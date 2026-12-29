import { z } from 'zod';

export const MAX_PASSWORD_LENGTH = 256;
export type SignInMethod = 'password' | 'sso';

export const createServiceAccountSchema = z
  .object({
    serviceId: z.string().trim().uuid('Select a valid service.'),
    accountIdentifier: z.string().trim().min(3, 'Enter the email address or username used to sign in.').max(160),
    displayLabel: z.string().trim().min(2, 'Enter a short name for this login.').max(120),
    isSharedAccount: z.boolean(),
    signInMethod: z.enum(['password', 'sso']),
    // Not trimmed: spaces can be a real part of a password.
    password: z.string().max(MAX_PASSWORD_LENGTH, `Use ${MAX_PASSWORD_LENGTH} characters or fewer.`)
  })
  .refine((v) => v.signInMethod === 'sso' || v.password.trim().length > 0, {
    path: ['password'],
    message: 'Enter the password, or choose company sign-in if there is none.'
  });

export type CreateServiceAccountFormValues = z.infer<typeof createServiceAccountSchema>;
