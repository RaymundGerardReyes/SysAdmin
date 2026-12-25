import type { ButtonHTMLAttributes } from 'react';
import { cn } from '@/lib/utils/cn';

export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  readonly variant?: 'secondary' | 'primary' | 'danger';
}

export function Button({
  variant = 'secondary',
  type = 'button',
  className,
  children,
  ...rest
}: ButtonProps) {
  return (
    <button
      type={type}
      className={cn(
        'eq-btn',
        variant === 'primary' && 'eq-btn-primary',
        variant === 'danger' && 'eq-btn-danger',
        className
      )}
      {...rest}
    >
      {children}
    </button>
  );
}
