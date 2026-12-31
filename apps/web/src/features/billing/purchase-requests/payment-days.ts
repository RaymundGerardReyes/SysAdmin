export const MAX_PAYMENT_DAYS = 90;

/** Blank means "use the default", which is saved as null and never as 0. */
export function parsePaymentDays(text: string): { readonly value: number | null; readonly error: string | null } {
  const trimmed = text.trim();
  if (!trimmed) return { value: null, error: null };
  const value = Number(trimmed);
  return /^\d+$/.test(trimmed) && value <= MAX_PAYMENT_DAYS
    ? { value, error: null }
    : { value: null, error: `Enter a whole number from 0 to ${MAX_PAYMENT_DAYS}, or leave it blank.` };
}
