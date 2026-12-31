export const CYCLE_TO_CODE: Record<string, '1' | '2' | '3' | '4'> = {
  Monthly: '1',
  Quarterly: '2',
  Annual: '3',
  OneTime: '4'
};

export const CYCLE_MONTHS: Record<string, number> = { Monthly: 1, Quarterly: 3, Annual: 12 };

/** The next due date one cycle later. A day the month does not have becomes its last day. Null for one-time plans. */
export function suggestNextDueDate(currentDueDate: string | null | undefined, cycle: string): string | null {
  const months = CYCLE_MONTHS[cycle];
  const match = /^(\d{4})-(\d{2})-(\d{2})$/.exec(currentDueDate ?? '');
  if (!months || !match) return null;
  const [year, month, day] = match.slice(1).map(Number);
  const lastDay = new Date(Date.UTC(year, month - 1 + months + 1, 0)).getUTCDate();
  return new Date(Date.UTC(year, month - 1 + months, Math.min(day, lastDay))).toISOString().slice(0, 10);
}
