import { z } from 'zod';

export const issueCredentialReleaseSchema = z.object({
  expiresInMinutes: z
    .number()
    .int()
    .min(1, 'Expiration must be at least 1 minute.')
    .max(1440, 'Expiration cannot exceed 24 hours (1440 minutes).')
    .optional(),
  secretVersionReference: z.string().trim().max(128).optional()
});

export const revokeCredentialReleaseSchema = z.object({
  auditReason: z.string().trim().min(3, 'A revocation reason is required.').max(500)
});

export type IssueCredentialReleaseFormValues = z.infer<typeof issueCredentialReleaseSchema>;
export type RevokeCredentialReleaseFormValues = z.infer<typeof revokeCredentialReleaseSchema>;
