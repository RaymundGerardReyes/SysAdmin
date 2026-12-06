import { cn } from '@/lib/utils/cn';

export interface SpinnerProps {
  readonly label?: string;
  readonly size?: 'sm' | 'md' | 'lg';
  readonly className?: string;
}

const SIZE_CLASS: Record<NonNullable<SpinnerProps['size']>, string> = {
  sm: 'h-4 w-4',
  md: 'h-6 w-6',
  lg: 'h-9 w-9'
};

/**
 * Accessible indeterminate loading spinner backed by native `<progress>`
 * following modern-web-guidance (spinner): conic-gradient + border-area with
 * mask-image fallback, forced-colors support, and reduced-motion slowdown.
 */
export function Spinner({ label = 'Loading', size = 'md', className }: SpinnerProps) {
  return (
    <progress
      aria-label={label}
      className={cn('eq-spinner', SIZE_CLASS[size], className)}
    />
  );
}
