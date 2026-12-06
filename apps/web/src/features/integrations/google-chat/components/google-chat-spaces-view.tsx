'use client';

import { useState } from 'react';
import type { GoogleChatSpace } from '../api/google-chat-inbox.client';

interface GoogleChatSpacesViewProps {
  readonly spaces: readonly GoogleChatSpace[];
  readonly isLoading: boolean;
  readonly onSelectSpace: (space: GoogleChatSpace) => void;
}

function getInitials(label: string): string {
  const parts = label.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return 'GC';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
}

function formatShortTime(iso: string | null): string {
  if (!iso) return '';
  const date = new Date(iso);
  if (Number.isNaN(date.getTime())) return '';
  return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
}

export function GoogleChatSpacesView({
  spaces,
  isLoading,
  onSelectSpace
}: GoogleChatSpacesViewProps) {
  const [filter, setFilter] = useState('');
  const normalized = filter.trim().toLowerCase();
  const visible = normalized
    ? spaces.filter((s) => s.displayName.toLowerCase().includes(normalized))
    : spaces;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '0.6rem' }}>
      <input
        type="search"
        value={filter}
        onChange={(e) => setFilter(e.target.value)}
        placeholder="Search spaces & direct messages…"
        aria-label="Filter Google Chat spaces"
        className="eq-input"
        style={{ inlineSize: '100%', minBlockSize: '40px', padding: '0.45rem 0.7rem', fontSize: '0.85rem' }}
      />

      <div
        role="list"
        aria-label="Google Chat Spaces"
        style={{ display: 'flex', flexDirection: 'column', gap: '0.4rem' }}
      >
        {isLoading && visible.length === 0 ? (
          <p style={{ margin: '0.5rem 0', fontSize: '0.82rem', color: 'var(--text-muted)', textAlign: 'center' }}>
            Loading your Google Chat spaces…
          </p>
        ) : visible.length === 0 ? (
          <p style={{ margin: '0.5rem 0', fontSize: '0.82rem', color: 'var(--text-muted)', textAlign: 'center' }}>
            {normalized ? 'No spaces match that search.' : 'No Google Chat spaces found yet.'}
          </p>
        ) : (
          visible.map((space) => {
            const isDm = space.spaceType === 'DIRECT_MESSAGE';
            const timeLabel = formatShortTime(space.lastActiveTimeUtc);
            const match = /^(.+?)\s+\(([^)]+@[^)]+)\)$/.exec(space.displayName);
            const titleText = match ? match[1] : space.displayName;
            const emailOrType = match ? match[2] : isDm ? 'Direct Message' : 'Space';
            const showSubtitle = emailOrType.toLowerCase() !== titleText.toLowerCase() || Boolean(timeLabel);
            return (
              <button
                key={space.spaceId}
                type="button"
                role="listitem"
                className="eq-gchat-space-row"
                onClick={() => onSelectSpace(space)}
                style={
                  space.hasUnread
                    ? { borderColor: 'color-mix(in srgb, var(--brand-accent) 45%, var(--border-subtle))' }
                    : undefined
                }
              >
                <span className="eq-gchat-avatar" aria-hidden="true">
                  {getInitials(titleText)}
                </span>
                <span style={{ flex: 1, minInlineSize: 0, display: 'flex', flexDirection: 'column', gap: '0.1rem' }}>
                  <span
                    style={{
                      fontSize: '0.84rem',
                      fontWeight: space.hasUnread ? 700 : 600,
                      overflow: 'hidden',
                      textOverflow: 'ellipsis',
                      whiteSpace: 'nowrap'
                    }}
                  >
                    {titleText}
                  </span>
                  {showSubtitle ? (
                    <span
                      style={{
                        fontSize: '0.72rem',
                        color: 'var(--text-muted)',
                        overflow: 'hidden',
                        textOverflow: 'ellipsis',
                        whiteSpace: 'nowrap'
                      }}
                    >
                      {emailOrType}
                      {timeLabel ? ` · ${timeLabel}` : ''}
                    </span>
                  ) : null}
                </span>
                {space.hasUnread ? (
                  <span
                    aria-label="Unread messages"
                    style={{
                      inlineSize: '0.55rem',
                      blockSize: '0.55rem',
                      borderRadius: '999px',
                      background: 'var(--brand-accent)',
                      flexShrink: 0
                    }}
                  />
                ) : null}
              </button>
            );
          })
        )}
      </div>
    </div>
  );
}
