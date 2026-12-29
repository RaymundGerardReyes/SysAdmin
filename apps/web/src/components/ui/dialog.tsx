'use client';

import { useEffect, useId, useRef, type ReactNode } from 'react';

export interface DialogProps {
  readonly preventCancel?: boolean;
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
 * - Animates via CSS `@starting-style` + `transition-behavior: allow-discrete` + `overlay`
 */
export function Dialog({ open, onClose, title, description, children, preventCancel }: DialogProps) {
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
      onCancel={(event) => { if (preventCancel) event.preventDefault(); }}
      className="eq-modal-dialog"
      aria-labelledby={titleId}
      aria-describedby={description ? descId : undefined}
    >
      <div className="mb-4 border-b border-border-subtle pb-3">
        <h1 id={titleId} className="m-0 text-lg font-semibold tracking-tight text-text-primary">
          {title}
        </h1>
        {description ? (
          <p id={descId} className="mt-1 mb-0 text-sm text-text-muted">
            {description}
          </p>
        ) : null}
      </div>
      {children}
    </dialog>
  );
}

export const ModalDialog = Dialog;
