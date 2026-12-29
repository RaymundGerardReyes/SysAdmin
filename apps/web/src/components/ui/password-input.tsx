'use client';

import { useState } from 'react';
import { Input, type InputProps } from './input';

/** Password field with a Show/Hide button. The browser is asked not to fill or save the value. */
export function PasswordInput(props: Omit<InputProps, 'type'>) {
  const [visible, setVisible] = useState(false);
  return (
    <div className="flex gap-2">
      <Input {...props} type={visible ? 'text' : 'password'} autoComplete="new-password" disableAutocorrect
        className="min-w-0 flex-1" />
      <button type="button" className="eq-btn" aria-controls={props.id} aria-pressed={visible}
        aria-label="Show password" onClick={() => setVisible((prev) => !prev)}>
        {visible ? 'Hide' : 'Show'}
      </button>
    </div>
  );
}
