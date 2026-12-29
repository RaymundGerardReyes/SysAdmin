'use client';

import { useEffect, useRef, useState, type FormEvent } from 'react';
import type { GoogleChatMessage, GoogleChatSpace } from '../api/google-chat-inbox.client';

interface GoogleChatThreadViewProps {
  readonly space: GoogleChatSpace;
  readonly messages: readonly GoogleChatMessage[];
  readonly isLoading: boolean;
  readonly isSending: boolean;
  readonly onBack: () => void;
  readonly onSend: (text: string) => Promise<boolean>;
}

function formatMessageTime(iso: string): string {
  const dt = new Date(iso);
  if (Number.isNaN(dt.getTime())) return '';
  return dt.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
}

export function GoogleChatThreadView({
  space,
  messages,
  isLoading,
  isSending,
  onBack,
  onSend
}: GoogleChatThreadViewProps) {
  const [draft, setDraft] = useState('');
  const endRef = useRef<HTMLDivElement | null>(null);

  useEffect(() => {
    if (typeof endRef.current?.scrollIntoView === 'function') {
      endRef.current.scrollIntoView({ block: 'end' });
    }
  }, [messages.length]);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!draft.trim() || isSending) return;
    const text = draft.trim();
    const ok = await onSend(text);
    if (ok) {
      setDraft('');
    }
  };

  const handleInsertPageLink = () => {
    if (typeof window === 'undefined') return;
    const snippet = `${document.title || 'EduQuest'} — ${window.location.href}`;
    setDraft((prev) => (prev ? `${prev} ${snippet}` : snippet));
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem', flex: 1, minBlockSize: 0 }}>
      <div style={{ display: 'flex', alignItems: 'center', justifyContent: 'space-between', gap: '0.5rem' }}>
        <button type="button" className="eq-gchat-footer-btn" onClick={onBack} aria-label="Back to spaces">
          ← Spaces
        </button>
        <strong
          style={{
            fontSize: '0.86rem',
            flex: 1,
            minInlineSize: 0,
            overflow: 'hidden',
            textOverflow: 'ellipsis',
            whiteSpace: 'nowrap'
          }}
        >
          {space.displayName}
        </strong>
      </div>

      <div
        role="log"
        aria-live="polite"
        style={{
          minBlockSize: '11rem',
          maxBlockSize: '16rem',
          overflowY: 'auto',
          overscrollBehavior: 'contain',
          display: 'flex',
          flexDirection: 'column',
          gap: '0.55rem',
          padding: '0.65rem',
          borderRadius: '0.75rem',
          border: '1px solid var(--border-subtle)',
          background: 'var(--surface-canvas)'
        }}
      >
        {isLoading && messages.length === 0 ? (
          <p style={{ margin: 0, fontSize: '0.82rem', color: 'var(--text-muted)', textAlign: 'center' }}>
            Loading messages…
          </p>
        ) : messages.length === 0 ? (
          <p style={{ margin: 0, fontSize: '0.82rem', color: 'var(--text-muted)', textAlign: 'center' }}>
            No recent messages in this space yet.
          </p>
        ) : (
          messages.map((msg) => (
            <article
              key={msg.messageName}
              style={{
                padding: '0.5rem 0.65rem',
                borderRadius: '0.65rem',
                background: 'var(--surface-card)',
                border: '1px solid var(--border-subtle)',
                fontSize: '0.82rem',
                lineHeight: 1.4
              }}
            >
              <div style={{ display: 'flex', justifyContent: 'space-between', gap: '0.5rem', marginBlockEnd: '0.18rem' }}>
                <strong style={{ fontSize: '0.76rem', color: 'var(--text-primary)' }}>{msg.senderDisplayName}</strong>
                <time style={{ fontSize: '0.7rem', color: 'var(--text-muted)' }}>
                  {formatMessageTime(msg.createTimeUtc)}
                </time>
              </div>
              <div style={{ color: 'var(--text-primary)', wordBreak: 'break-word', whiteSpace: 'pre-wrap' }}>
                {msg.text}
              </div>
            </article>
          ))
        )}
        <div ref={endRef} />
      </div>

      <form onSubmit={(e) => void handleSubmit(e)} style={{ display: 'flex', flexDirection: 'column', gap: '0.4rem' }}>
        <div style={{ display: 'flex', gap: '0.4rem' }}>
          <input
            type="text"
            value={draft}
            onChange={(e) => setDraft(e.target.value)}
            placeholder="Write a reply…"
            aria-label="Message text"
            className="eq-input"
            style={{ flex: 1, minBlockSize: '40px', padding: '0.45rem 0.65rem', fontSize: '0.84rem' }}
            disabled={isSending}
          />
          <button
            type="submit"
            className="eq-btn eq-btn-primary"
            style={{ minBlockSize: '40px', padding: '0.45rem 0.85rem', fontSize: '0.82rem' }}
            disabled={isSending || !draft.trim()}
          >
            {isSending ? '…' : 'Send'}
          </button>
        </div>
        <button
          type="button"
          className="eq-gchat-footer-btn"
          style={{ alignSelf: 'flex-start', fontSize: '0.74rem', minBlockSize: '30px' }}
          onClick={handleInsertPageLink}
        >
          + Insert Current Panel Link
        </button>
      </form>
    </div>
  );
}
