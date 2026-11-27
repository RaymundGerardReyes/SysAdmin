'use client';

import { useEffect, useId, useRef, type ReactNode } from 'react';

export interface DialogProps {
  readonly open: boolean;
  readonly onClose: (returnValue?: string) => void;
  readonly title: string;
  readonly description?: string;
  readonly children: ReactNode;
}

/**
 * Native modal `<dialog>` wrapper following modern-web-guidance:
 * - No `role="dialog"` or `aria-modal` (native modal provides both + top-layer + inert page)
 * - Opened strictly via `showModal()` (never `open` attribute)
 * - Resets `dialog.returnValue = ''` on `close` to prevent stale returnValue leaks
 * - Uses `<h1 id={titleId}>` for modal independent heading outline
 */
export function Dialog({ open, onClose, title, description, children }: DialogProps) {
  const dialogRef = useRef<HTMLDialogElement | null>(null);
  const titleId = useId();
  const descId = useId();

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;

    if (open && !dialog.open) {
      dialog.showModal();
    } else if (!open && dialog.open) {
      dialog.close();
    }
  }, [open]);

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;

    const handleNativeClose = () => {
      const choice = dialog.returnValue;
      dialog.returnValue = '';
      onClose(choice);
    };

    dialog.addEventListener('close', handleNativeClose);
    return () => dialog.removeEventListener('close', handleNativeClose);
  }, [onClose]);

  return (
    <dialog
      ref={dialogRef}
      aria-labelledby={titleId}
      aria-describedby={description ? descId : undefined}
    >
      <h1 id={titleId} style={{ marginBlockStart: 0, fontSize: '1.25rem' }}>
        {title}
      </h1>
      {description ? (
        <p id={descId} style={{ color: 'var(--text-muted)', marginBlockEnd: '1rem' }}>
          {description}
        </p>
      ) : null}
      {children}
    </dialog>
  );
}

export const ModalDialog = Dialog;
