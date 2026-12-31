'use client';

import { useEffect, useId, useRef, useState } from 'react';
import { usePathname } from 'next/navigation';
import { useChatViewport } from '@/features/integrations/google-chat/hooks/use-chat-viewport';
import { Button } from '@/components/ui/button';
import { useGoogleChatInbox } from '@/features/integrations/google-chat/hooks/use-google-chat-inbox';
import { useGoogleChatOAuthPopup } from '@/features/integrations/google-chat/hooks/use-google-chat-oauth-popup';
import { GoogleChatSpacesView } from '@/features/integrations/google-chat/components/google-chat-spaces-view';
import { GoogleChatThreadView } from '@/features/integrations/google-chat/components/google-chat-thread-view';
import '@/features/integrations/google-chat/google-chat-widget.css';

export interface FloatingGoogleChatWidgetProps {
  readonly userDisplayName: string;
  readonly chatUrl?: string;
  readonly googleClientId?: string;
}

export function FloatingGoogleChatWidget({
  userDisplayName,
  chatUrl = process.env.NEXT_PUBLIC_GOOGLE_CHAT_URL || 'https://chat.google.com',
  googleClientId
}: FloatingGoogleChatWidgetProps) {
  const popoverId = `gchat-${useId().replace(/:/g, '')}`;
  const pathname = usePathname() ?? '/overview';
  const triggerRef = useRef<HTMLButtonElement | null>(null);
  const popoverRef = useRef<HTMLElement | null>(null);
  const [isOpen, setIsOpen] = useState(false);
  const [copiedNotice, setCopiedNotice] = useState<string | null>(null);
  const [popupError, setPopupError] = useState<string | null>(null);

  const inbox = useGoogleChatInbox(isOpen);
  const oauth = useGoogleChatOAuthPopup(googleClientId);

  useEffect(() => {
    const el = popoverRef.current;
    if (!el) return;
    const handleToggle = (event: Event) => {
      const openNow = (event as ToggleEvent).newState === 'open';
      setIsOpen(openNow);
      if (openNow) {
        el.querySelector<HTMLButtonElement>('[aria-label="Close Google Chat panel"]')?.focus({ preventScroll: true });
      } else {
        setCopiedNotice(null);
        el.querySelector('details')?.removeAttribute('open');
        requestAnimationFrame(() => {
          if (document.activeElement === document.body || el.contains(document.activeElement))
            triggerRef.current?.focus({ preventScroll: true });
        });
      }
    };
    el.addEventListener('toggle', handleToggle);
    return () => el.removeEventListener('toggle', handleToggle);
  }, []);

  useChatViewport(isOpen, popoverRef);

  const handleClose = () => popoverRef.current?.hidePopover();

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

  const handleConnect = async () => {
    setPopupError(null);
    try {
      const code = await oauth.requestAuthorizationCode();
      await inbox.handleConnectWithCode(code);
    } catch (err) {
      setPopupError(err instanceof Error ? err.message : 'Google Chat sign-in cancelled.');
    }
  };

  const displayError = popupError ?? inbox.errorMessage;
  const isLiveConnected = Boolean(inbox.status?.isEnabled && inbox.status.isConnected);
  const needsReauth = Boolean(inbox.status?.isEnabled && inbox.status.status === 'ReauthRequired');
  const isDisabled = Boolean(inbox.status && !inbox.status.isEnabled);

  const pillTone = isLiveConnected ? 'live' : needsReauth ? 'warn' : 'muted';
  const pillLabel = isLiveConnected
    ? 'Live'
    : needsReauth
      ? 'Reconnect'
      : inbox.status?.isEnabled
        ? 'Not Connected'
        : 'Quick Launch';

  return (
    <>
      <button
        ref={triggerRef}
        type="button"
        className="eq-gchat-fab"
        hidden={isOpen}
        aria-label={isOpen ? 'Close Google Chat quick panel' : 'Open Google Chat quick panel'}
        aria-expanded={isOpen}
        aria-controls={popoverId}
        {...({ popoverTarget: popoverId } as Record<string, string>)}
      >
        <svg width="19" height="19" viewBox="0 0 24 24" fill="none" aria-hidden="true" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round">
          <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z" />
        </svg>
        <span className="hidden sm:inline">Google Chat</span>
        {isLiveConnected ? <span className="eq-gchat-fab-dot" aria-hidden="true" /> : null}
        {inbox.unreadCount > 0 ? (
          <span className="eq-gchat-fab-badge" aria-label={`${inbox.unreadCount} unread spaces`}>
            {inbox.unreadCount > 99 ? '99+' : inbox.unreadCount}
          </span>
        ) : null}
      </button>

      <section
        ref={popoverRef}
        id={popoverId}
        className="eq-gchat-popover"
        aria-label="Google Chat Quick Panel"
        {...({ popover: 'auto' } as Record<string, string>)}
      >
        <header className="eq-gchat-header">
          <div className="eq-gchat-title-wrap">
            <span className="eq-gchat-brand-icon" aria-hidden="true">
              <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.2" strokeLinecap="round" strokeLinejoin="round">
                <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z" />
              </svg>
            </span>
            <div style={{ minInlineSize: 0 }}>
              <div style={{ display: 'flex', alignItems: 'center', gap: '0.4rem' }}>
                <strong style={{ fontSize: '0.92rem' }}>Google Chat</strong>
                <span className="eq-gchat-pill" data-tone={pillTone}>{pillLabel}</span>
              </div>
              <div style={{ fontSize: '0.72rem', color: 'var(--text-muted)', overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                {isLiveConnected && inbox.status?.googleEmail ? inbox.status.googleEmail : `${userDisplayName} · ${pathname}`}
              </div>
            </div>
          </div>

          <div style={{ display: 'flex', alignItems: 'center', gap: '0.2rem' }}>
            <button type="button" className="eq-gchat-icon-btn" aria-label="Refresh Google Chat" onClick={() => void inbox.refreshActiveView()} disabled={inbox.isLoading}>
              ↻
            </button>
            <details className="eq-gchat-more" onBlur={event => {
              if (!event.currentTarget.contains(event.relatedTarget)) event.currentTarget.open = false;
            }}>
              <summary aria-label="More chat actions" className="eq-gchat-icon-btn">•••</summary>
              <div onClick={e => e.currentTarget.closest('details')?.removeAttribute('open')}>
                <a href={chatUrl} target="_blank" rel="noopener noreferrer">Open Google Chat ↗</a>
                <button type="button" onClick={handleCopyContext}>Copy Current Panel Link</button>
                {isLiveConnected && <button type="button" disabled={inbox.isLoading}
                  onClick={inbox.handleDisconnect}>Disconnect</button>}
              </div>
            </details>
            <button type="button" className="eq-gchat-icon-btn" aria-label="Close Google Chat panel" onClick={handleClose}>
              ✕
            </button>
          </div>
        </header>

        <div className="eq-gchat-body" data-live={isLiveConnected}>
          {isLiveConnected ? (
            inbox.activeSpace ? (
              <GoogleChatThreadView
                key={inbox.activeSpace.spaceId}
                draft={inbox.draft}
                setDraft={inbox.setDraft}
                isOwn={inbox.isOwn}
                space={inbox.activeSpace}
                messages={inbox.messages}
                isLoading={inbox.isLoading}
                isSending={inbox.isSending}
                onBack={() => inbox.setActiveSpace(null)}
                onSend={inbox.sendMessage}
              />
            ) : (
              <GoogleChatSpacesView
                spaces={inbox.spaces}
                isLoading={inbox.isLoading}
                onSelectSpace={inbox.openSpace}
              />
            )
          ) : inbox.status?.isEnabled ? (
            <div className="eq-gchat-card">
              <strong style={{ fontSize: '0.88rem' }}>
                {needsReauth ? 'Reconnect your Google Chat session' : 'Connect your personal Google Chat'}
              </strong>
              <p style={{ margin: 0, fontSize: '0.8rem', color: 'var(--text-muted)' }}>
                {needsReauth
                  ? 'Your Google Chat authorization expired or was revoked. Re-authorize to resume live spaces and replies.'
                  : 'Sign in with your Google Workspace account to read spaces, track unread badges, and reply without leaving EduQuest.'}
              </p>
              <Button
                type="button"
                variant="primary"
                onClick={() => void handleConnect()}
                disabled={oauth.isLaunching || inbox.isLoading}
                style={{ inlineSize: '100%' }}
              >
                {oauth.isLaunching
                  ? 'Waiting for Google sign-in…'
                  : needsReauth
                    ? 'Reconnect Google Chat'
                    : 'Connect Personal Google Chat'}
              </Button>
            </div>
          ) : isDisabled ? (
            <div className="eq-gchat-card">
              <strong style={{ fontSize: '0.86rem' }}>Quick-Launch Mode Active</strong>
              <p style={{ margin: 0, fontSize: '0.79rem', color: 'var(--text-muted)' }}>
                Live in-app spaces &amp; replies are disabled in <code>.env</code>. Set <code>Integrations__GoogleChatInbox__Enabled=true</code>, <code>GOOGLE_CHAT_OAUTH_CLIENT_SECRET</code>, and <code>GOOGLE_CHAT_TOKEN_ENCRYPTION_KEY</code> via <code>dotenvx</code> and restart the API to enable live OAuth sign-in.
              </p>
              <a href={chatUrl} target="_blank" rel="noopener noreferrer" className="eq-btn eq-btn-primary" style={{ textDecoration: 'none', inlineSize: '100%' }}>
                Open Google Chat Workspace
              </a>
            </div>
          ) : (
            <p style={{ margin: '0.75rem 0', fontSize: '0.82rem', color: 'var(--text-muted)', textAlign: 'center' }}>
              Checking Google Chat connection…
            </p>
          )}

          {displayError ? (
            <p role="alert" style={{ margin: 0, fontSize: '0.78rem', color: 'var(--status-danger)' }}>
              {displayError}
            </p>
          ) : null}

          {copiedNotice ? (
            <p role="status" aria-live="polite" style={{ margin: 0, fontSize: '0.78rem', color: 'var(--status-success)' }}>
              {copiedNotice}
            </p>
          ) : null}
        </div>


      </section>
    </>
  );
}
