'use client';

import { useEffect, useId, useRef, useState } from 'react';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { RoleAwareNav } from './role-aware-nav';

export interface MobileNavDrawerProps {
  readonly session: AuthenticatedSessionContext | null;
}

export function MobileNavDrawer({ session }: MobileNavDrawerProps) {
  const drawerId = `nav-drawer-${useId().replace(/:/g, '')}`;
  const dialogRef = useRef<HTMLDialogElement | null>(null);
  const triggerRef = useRef<HTMLButtonElement | null>(null);
  const [isOpen, setIsOpen] = useState(false);

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;
    const handleClose = () => {
      setIsOpen(false);
      triggerRef.current?.focus();
    };
    dialog.addEventListener('close', handleClose);
    return () => dialog.removeEventListener('close', handleClose);
  }, []);

  const openDrawer = () => {
    const dialog = dialogRef.current;
    if (!dialog) return;
    if (typeof dialog.showModal === 'function' && !dialog.open) {
      dialog.showModal();
    }
    setIsOpen(true);
  };

  const closeDrawer = () => {
    const dialog = dialogRef.current;
    if (dialog && typeof dialog.close === 'function' && dialog.open) {
      dialog.close();
    } else {
      setIsOpen(false);
      triggerRef.current?.focus();
    }
  };

  return (
    <div className="min-[900px]:hidden">
      <button
        ref={triggerRef}
        type="button"
        className="eq-btn px-2.5"
        aria-label="Open navigation menu"
        aria-expanded={isOpen}
        aria-controls={drawerId}
        onClick={openDrawer}
      >
        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" aria-hidden="true">
          <path d="M4 6h16M4 12h16M4 18h16" />
        </svg>
        <span className="sr-only">Menu</span>
      </button>

      <dialog
        ref={dialogRef}
        id={drawerId}
        className="eq-nav-drawer"
        aria-label="Workspace navigation"
        onClick={(e) => {
          if (e.target === dialogRef.current) closeDrawer();
        }}
      >
        <div className="eq-nav-drawer-sheet p-4">
          <div className="mb-4 flex items-center justify-between border-b border-border-subtle pb-3">
            <div>
              <strong className="block text-base font-semibold tracking-tight">EduQuest Admin</strong>
              <span className="text-xs text-text-muted">Internal Control Plane</span>
            </div>
            <button
              type="button"
              className="eq-btn px-2.5"
              aria-label="Close navigation menu"
              onClick={closeDrawer}
            >
              ✕
            </button>
          </div>
          <RoleAwareNav session={session} onNavigate={closeDrawer} layoutIdPrefix="mobile-drawer" />
        </div>
      </dialog>
    </div>
  );
}
