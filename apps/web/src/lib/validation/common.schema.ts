import { z } from 'zod';

export const businessIdSchema = (prefix: string) =>
  z
    .string()
    .trim()
    .toUpperCase()
    .regex(new RegExp(`^${prefix}-[A-Z0-9]{2,16}$`), `Must match ${prefix}-<ALPHANUMERIC> format.`);

export const auditReasonSchema = z
  .string()
  .trim()
  .min(5, 'Provide a clear audit reason (at least 5 characters).')
  .max(500, 'Audit reason must be 500 characters or fewer.');

export const AuditReasonSchema = auditReasonSchema;

export const rowVersionSchema = z.number().int().positive('Expected a positive optimistic concurrency rowVersion.');
