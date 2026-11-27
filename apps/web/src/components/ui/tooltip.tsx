import { useId, type ReactNode } from 'react';

export interface TooltipProps {
  readonly text: string;
  readonly children: ReactNode;
}

export function Tooltip({ text, children }: TooltipProps) {
  const tipId = useId();
  return (
    <span aria-describedby={tipId} title={text} style={{ position: 'relative' }}>
      {children}
      <span id={tipId} role="tooltip" className="visually-hidden">
        {text}
      </span>
    </span>
  );
}
