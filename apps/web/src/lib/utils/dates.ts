export function formatIsoDate(isoDateOrUtc: string | null | undefined): string {
  if (!isoDateOrUtc) return '—';
  if (/^\d{4}-\d{2}-\d{2}$/.test(isoDateOrUtc)) return isoDateOrUtc;
  const parsed = new Date(isoDateOrUtc);
  if (Number.isNaN(parsed.getTime())) return isoDateOrUtc;
  return parsed.toISOString().slice(0, 10);
}

export function formatUtcTimestamp(isoUtc: string | null | undefined): string {
  if (!isoUtc) return '—';
  const parsed = new Date(isoUtc);
  if (Number.isNaN(parsed.getTime())) return isoUtc;
  return `${parsed.toISOString().slice(0, 19).replace('T', ' ')} UTC`;
}

export function daysUntilDate(targetIsoDate: string, referenceIsoDate?: string): number {
  const ref = referenceIsoDate ? new Date(`${referenceIsoDate}T00:00:00Z`) : new Date();
  const refMidnightUtc = Date.UTC(ref.getUTCFullYear(), ref.getUTCMonth(), ref.getUTCDate());
  const [y, m, d] = targetIsoDate.split('-').map(Number);
  const targetUtc = Date.UTC(y, m - 1, d);
  return Math.round((targetUtc - refMidnightUtc) / 86_400_000);
}

/** Date and time in the reader's own time zone, e.g. "Dec 29, 2026, 11:16 AM". */
export function formatLocalDateTime(isoUtc: string | null | undefined, timeZone?: string): string {
  return formatLocal(isoUtc, { dateStyle: 'medium', timeStyle: 'short', timeZone });
}

export function formatLocalDate(isoUtc: string | null | undefined, timeZone?: string): string {
  return formatLocal(isoUtc, { dateStyle: 'medium', timeZone });
}

function formatLocal(isoUtc: string | null | undefined, options: Intl.DateTimeFormatOptions): string {
  if (!isoUtc) return '—';
  const parsed = new Date(isoUtc);
  return Number.isNaN(parsed.getTime()) ? isoUtc : new Intl.DateTimeFormat('en-US', options).format(parsed);
}
