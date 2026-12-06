'use client';

import { useEffect, useId, useRef, useState } from 'react';
import { usePathname } from 'next/navigation';
import { Button } from '@/components/ui/button';

export interface FloatingGoogleChatWidgetProps {
  readonly userDisplayName: string;
  readonly chatUrl?: string;
}

export function FloatingGoogleChatWidget({
  userDisplayName,
  chatUrl = process.env.NEXT_PUBLIC_GOOGLE_CHAT_URL || 'https://chat.google.com'
}: FloatingGoogleChatWidgetProps) {
  const popoverId = `gchat-${useId().replace(/:/g, '')}`;
  const pathname = usePathname() ?? '/overview';
  const triggerRef = useRef<HTMLButtonElement | null>(null);
  const popoverRef = useRef<HTMLElement | null>(null);
  const [isOpen, setIsOpen] = useState(false);
  const [copiedNotice, setCopiedNotice] = useState<string | null>(null);

  useEffect(() => {
    const el = popoverRef.current;
    if (!el) return;

    const handleToggle = (event: Event) => {
      const toggleEvent = event as ToggleEvent;
      const openNow = toggleEvent.newState === 'open';
      setIsOpen(openNow);
      if (!openNow) setCopiedNotice(null);
    };

    el.addEventListener('toggle', handleToggle);
    return () => el.removeEventListener('toggle', handleToggle);
  }, []);

  const handleClose = () => {
    const el = popoverRef.current as (HTMLElement & { hidePopover?: () => void }) | null;
    if (el && typeof el.hidePopover === 'function') {
      el.hidePopover();
    } else {
      setIsOpen(false);
    }
    triggerRef.current?.focus();
  };

  const handleCopyContext = async () => {
    if (typeof window === 'undefined') return;
    const text = `${document.title || 'EduQuest'} — ${window.location.href}`;
    try {
      await navigator.clipboard.writeText(text);
      setCopiedNotice('Panel link copied for Google Chat.');
    } catch {
      setCopiedNotice(`Copy this link: ${window.location.href}`);
    }
  };

  return (
    <>
      <button
        ref={triggerRef}
        type="button"
        className="eq-gchat-fab"
        aria-label={isOpen ? 'Close Google Chat quick panel' : 'Open Google Chat quick panel'}
        aria-expanded={isOpen}
        aria-controls={popoverId}
        {...({ popoverTarget: popoverId } as Record<string, string>)}
      >
        <svg
          width="20"
          height="20"
          viewBox="0 0 24 24"
          fill="none"
          aria-hidden="true"
          stroke="currentColor"
          strokeWidth="2"
          strokeLinecap="round"
          strokeLinejoin="round"
        >
          <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z" />
        </svg>
        <span>Google Chat</span>
      </button>

      <section
        ref={popoverRef}
        id={popoverId}
        className="eq-gchat-popover"
        aria-label="Google Chat Quick Panel"
        {...({ popover: 'auto' } as Record<string, string>)}
      >
        <div
          style={{
            display: 'flex',
            justifyContent: 'space-between',
            alignItems: 'center',
            gap: '0.5rem',
            marginBlockEnd: '0.75rem'
          }}
        >
          <strong style={{ fontSize: '0.95rem' }}>Google Chat</strong>
          <Button type="button" aria-label="Close Google Chat panel" onClick={handleClose}>
            Close
          </Button>
        </div>

        <p style={{ margin: '0 0 0.75rem', fontSize: '0.8125rem', color: 'var(--text-muted)' }}>
          Signed in as <strong>{userDisplayName}</strong> on <code>{pathname}</code>.
        </p>

        <div style={{ display: 'flex', flexDirection: 'column', gap: '0.5rem' }}>
          <a
            href={chatUrl}
            target="_blank"
            rel="noopener noreferrer"
            className="eq-btn eq-btn-primary"
            style={{ textDecoration: 'none', inlineSize: '100%' }}
          >
            Open Google Chat Workspace
          </a>
          <Button
            type="button"
            onClick={() => void handleCopyContext()}
            style={{ inlineSize: '100%' }}
          >
            Copy Current Panel Link
          </Button>
        </div>

        {copiedNotice ? (
          <p
            role="status"
            aria-live="polite"
            style={{ margin: '0.625rem 0 0', fontSize: '0.8125rem', color: 'var(--status-success)' }}
          >
            {copiedNotice}
          </p>
        ) : null}
      </section>
    </>
  );
}
