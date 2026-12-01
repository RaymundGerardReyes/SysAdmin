import { forwardRef, type InputHTMLAttributes } from 'react';
import { cn } from '@/lib/utils/cn';

export interface InputProps extends InputHTMLAttributes<HTMLInputElement> {
  readonly isCodeOrIdentifier?: boolean;
  readonly disableAutocorrect?: boolean;
}

export const Input = forwardRef<HTMLInputElement, InputProps>(function Input(
  {
    isCodeOrIdentifier = false,
    disableAutocorrect = false,
    type = 'text',
    className,
    ...rest
  },
  ref
) {
  const disableAutoText =
    isCodeOrIdentifier ||
    disableAutocorrect ||
    type === 'email' ||
    type === 'search' ||
    type === 'url';

  return (
    <input
      ref={ref}
      type={type}
      className={cn('eq-input', className)}
      autoCorrect={disableAutoText ? 'off' : rest.autoCorrect}
      autoCapitalize={disableAutoText ? 'none' : rest.autoCapitalize}
      spellCheck={disableAutoText ? false : rest.spellCheck}
      {...rest}
    />
  );
});

Input.displayName = 'Input';