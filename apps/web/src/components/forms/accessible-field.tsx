import type { ReactNode } from 'react';

export interface ControlAriaProps {
  readonly id: string;
  readonly 'aria-describedby'?: string;
  readonly 'aria-invalid'?: true;
  readonly required?: boolean;
}

export interface AccessibleFieldProps {
  readonly id: string;
  readonly label: string;
  readonly hint?: string;
  readonly error?: string | null;
  readonly required?: boolean;
  readonly children: (ariaProps: ControlAriaProps) => ReactNode;
}

export function AccessibleField({
  id,
  label,
  hint,
  error,
  required = false,
  children
}: AccessibleFieldProps) {
  const hintId = `${id}-hint`;
  const errorId = `${id}-error`;
  const describedBy = [hint ? hintId : null, error ? errorId : null].filter(Boolean).join(' ') || undefined;

  return (
    <div className="eq-field">
      <label htmlFor={id} style={{ fontWeight: 600 }}>
        {label}
        {required ? <span aria-hidden="true"> *</span> : null}
      </label>
      {hint ? (
        <span id={hintId} style={{ fontSize: '0.875rem', color: 'var(--text-muted)' }}>
          {hint}
        </span>
      ) : null}
      {children({
        id,
        'aria-describedby': describedBy,
        'aria-invalid': error ? true : undefined,
        required
      })}
      {error ? (
        <span
          id={errorId}
          role="alert"
          style={{ fontSize: '0.875rem', fontWeight: 600, color: 'var(--status-danger)' }}
        >
          {error}
        </span>
      ) : null}
    </div>
  );
}
