'use client';

import { useLayoutEffect, useRef, useState } from 'react';
import type { GoogleChatMessage, GoogleChatSpace } from '../api/google-chat-inbox.client';

interface Props {
  space: GoogleChatSpace;
  messages: readonly GoogleChatMessage[];
  isLoading: boolean;
  isSending: boolean;
  draft: string;
  setDraft: (value: string) => void;
  isOwn: (message: GoogleChatMessage) => boolean;
  onBack: () => void;
  onSend: (text: string) => Promise<boolean>;
}

function day(date: Date) {
  if (isNaN(date.getTime())) return '';
  return date.toDateString() === new Date().toDateString() ? 'Today'
    : date.toLocaleDateString([], { month: 'short', day: 'numeric', year: 'numeric' });
}

export function GoogleChatThreadView({
  space, messages, isLoading, isSending, draft, setDraft, isOwn, onBack, onSend
}: Props) {
  const log = useRef<HTMLDivElement>(null);
  const input = useRef<HTMLTextAreaElement>(null);
  const pinned = useRef(true);
  const lastHeight = useRef(0);
  const [showJump, setShowJump] = useState(false);
  const latest = messages.at(-1)?.messageName;

  function jump() {
    if (log.current) log.current.scrollTop = log.current.scrollHeight;
    pinned.current = true;
    setShowJump(false);
  }

  useLayoutEffect(() => {
    const el = log.current;
    if (!el || typeof ResizeObserver === 'undefined') return;
    const observer = new ResizeObserver(() => {
      if (!el.clientHeight) return;
      lastHeight.current = el.clientHeight;
      if (pinned.current || el.scrollHeight - el.clientHeight - el.scrollTop < 32) jump();
    });
    observer.observe(el);
    return () => observer.disconnect();
  }, []);

  useLayoutEffect(() => {
    if (pinned.current) jump();
    else setShowJump(true);
  }, [latest]);

  useLayoutEffect(() => {
    const el = input.current;
    if (!el) return;
    el.style.height = 'auto';
    el.style.height = el.scrollHeight + 'px';
    if (pinned.current) jump();
  }, [draft]);

  async function submit() {
    if (!draft.trim() || isSending) return;
    input.current?.focus();
    if (await onSend(draft)) jump();
  }

  return (
    <div className="eq-gchat-thread">
      <div className="eq-gchat-recipient">
        <button type="button" aria-label="Back to spaces" onClick={onBack}>← Spaces</button>
        <strong title={space.displayName}>{space.displayName}</strong>
      </div>
      <div className="eq-gchat-history">
        <div ref={log} role="log" tabIndex={0} aria-label="Messages" aria-live="polite"
          onScroll={event => {
            const el = event.currentTarget;
            if (!el.clientHeight || el.clientHeight !== lastHeight.current) return;
            pinned.current = el.scrollHeight - el.clientHeight - el.scrollTop < 32;
            setShowJump(!pinned.current);
          }}>
          {!messages.length && <p>{isLoading ? 'Loading messages…' : 'No messages yet'}</p>}
          {messages.map((msg, i) => {
            const date = new Date(msg.createTimeUtc);
            const label = day(date);
            const mine = isOwn(msg);
            return (
              <div key={msg.messageName}>
                {(!i || label !== day(new Date(messages[i - 1].createTimeUtc))) &&
                  <div className="eq-gchat-day">{label}</div>}
                <article data-own={mine}>
                  <div className="eq-gchat-meta">
                    <strong>{mine ? 'You' : msg.senderDisplayName}</strong>
                    <time dateTime={msg.createTimeUtc}>{isNaN(date.getTime()) ? '' :
                      date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}</time>
                  </div>
                  <div dir="auto">{msg.text}</div>
                </article>
              </div>
            );
          })}
        </div>
        {showJump && <button className="eq-gchat-jump" onClick={jump}>↓ Jump to latest</button>}
      </div>
      <form onSubmit={e => { e.preventDefault(); void submit(); }}>
        <button type="button" className="eq-gchat-icon-btn" title="Insert current panel link"
          aria-label="Insert current panel link" onClick={() => {
            setDraft((draft ? draft + ' ' : '') + (document.title || 'EduQuest') + ' — ' + location.href);
            input.current?.focus();
          }}>
          <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" aria-hidden="true">
            <path d="M10 14l4-4m-5 0-3 3a4 4 0 0 0 6 6l3-3m0-2 3-3a4 4 0 0 0-6-6L9 8"/>
          </svg>
        </button>
        <textarea ref={input} rows={1} aria-label="Message text" placeholder="Write a reply…"
          value={draft} onChange={e => setDraft(e.target.value)}
          onKeyDown={e => {
            if (e.key === 'Enter' && !e.shiftKey && !e.nativeEvent.isComposing) {
              e.preventDefault();
              void submit();
            }
          }} />
        <button className="eq-gchat-send" type="submit" disabled={!draft.trim() || isSending}>
          {isSending ? 'Sending…' : 'Send'}
        </button>
      </form>
    </div>
  );
}
