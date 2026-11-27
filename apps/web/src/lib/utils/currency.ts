export function formatCurrency(amount: number, currencyCode = 'PHP'): string {
  const normalized = (currencyCode || 'PHP').trim().toUpperCase();
  return new Intl.NumberFormat('en-PH', {
    style: 'currency',
    currency: normalized,
    minimumFractionDigits: 2,
    maximumFractionDigits: 2
  }).format(amount);
}
