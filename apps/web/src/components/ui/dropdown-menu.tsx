'use client';

import { useId, type ReactNode } from 'react';
import { Button } from './button';

export interface DropdownMenuProps {
  readonly label: string;
  readonly children: ReactNode;
}

export function DropdownMenu({ label, children }: DropdownMenuProps) {
  const popoverId = useId();
  return (
    <div style={{ display: 'inline-block', position: 'relative' }}>
      <Button popoverTarget={popoverId}>{label}</Button>
      <div id={popoverId} popover="auto">
        {children}
      </div>
    </div>
  );
}
