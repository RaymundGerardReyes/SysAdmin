import { describe, expect, it, vi, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import { FloatingGoogleChatWidget } from '@/components/navigation/floating-google-chat-widget';

vi.mock('next/navigation', () => ({
  usePathname: () => '/billing/subscriptions'
}));

describe('FloatingGoogleChatWidget (v1.12.0 Live Inbox)', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('renders unread badge, lists spaces, opens thread, and sends a reply when connected', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url.endsWith('/api/v1/integrations/google-chat/status')) {
        return new Response(
          JSON.stringify({
            isEnabled: true,
            isConnected: true,
            status: 'Connected',
            googleEmail: 'admin@eduquest.test',
            grantedScopes: ['openid', 'email'],
            connectedAtUtc: '2026-12-06T00:00:00Z',
            accessTokenExpiresAtUtc: '2026-12-06T01:00:00Z'
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      if (url.includes('/api/v1/integrations/google-chat/spaces?')) {
        return new Response(
          JSON.stringify({
            spaces: [
              {
                spaceId: 'AAAA123',
                spaceName: 'spaces/AAAA123',
                displayName: 'IT Ops',
                spaceType: 'SPACE',
                hasUnread: true,
                lastActiveTimeUtc: '2026-12-06T01:00:00Z',
                lastReadTimeUtc: null
              }
            ],
            unreadSpaceCount: 1,
            nextPageToken: null
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      if (url.includes('/spaces/AAAA123/messages') && (!init?.method || init.method === 'GET')) {
        return new Response(
          JSON.stringify({
            spaceId: 'AAAA123',
            messages: [
              {
                messageName: 'spaces/AAAA123/messages/m1',
                senderName: 'users/1',
                senderDisplayName: 'Jane Doe',
                text: 'Please check SUB-00001',
                createTimeUtc: '2026-12-06T01:00:00Z',
                threadName: null
              }
            ],
            nextPageToken: null
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      if (url.includes('/spaces/AAAA123/read-state')) {
        return new Response(
          JSON.stringify({ spaceId: 'AAAA123', lastReadTimeUtc: '2026-12-06T01:01:00Z' }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      if (url.includes('/spaces/AAAA123/messages') && init?.method === 'POST') {
        return new Response(
          JSON.stringify({
            messageName: 'spaces/AAAA123/messages/m2',
            senderName: 'users/me',
            senderDisplayName: 'Admin User',
            text: 'On it!',
            createTimeUtc: '2026-12-06T01:02:00Z',
            threadName: null
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      return new Response('{}', { status: 404 });
    });

    vi.stubGlobal('fetch', fetchMock);

    render(<FloatingGoogleChatWidget userDisplayName="Admin User" />);

    await waitFor(() => {
      expect(screen.getByLabelText('1 unread spaces')).toBeInTheDocument();
      expect(screen.getByText('IT Ops')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByText('IT Ops'));

    await waitFor(() => {
      expect(screen.getByText('Please check SUB-00001')).toBeInTheDocument();
    });

    fireEvent.change(screen.getByLabelText('Message text'), { target: { value: 'On it!' } });
    fireEvent.click(screen.getByRole('button', { name: 'Send' }));

    await waitFor(() => {
      expect(screen.getByText('On it!')).toBeInTheDocument();
    });
  });

  it('shows Connect Personal Google Chat CTA when enabled but not connected', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async () =>
        new Response(
          JSON.stringify({
            isEnabled: true,
            isConnected: false,
            status: 'Disconnected',
            googleEmail: null,
            grantedScopes: [],
            connectedAtUtc: null,
            accessTokenExpiresAtUtc: null
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        )
      )
    );

    render(<FloatingGoogleChatWidget userDisplayName="Admin User" />);

    await waitFor(() => {
      expect(screen.getByRole('button', { name: 'Connect Personal Google Chat' })).toBeInTheDocument();
    });
  });

  it('shows Quick-Launch Mode setup guidance when live inbox is disabled in .env', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn(async () =>
        new Response(
          JSON.stringify({
            isEnabled: false,
            isConnected: false,
            status: 'Disabled',
            googleEmail: null,
            grantedScopes: [],
            connectedAtUtc: null,
            accessTokenExpiresAtUtc: null
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        )
      )
    );

    render(<FloatingGoogleChatWidget userDisplayName="Admin User" />);

    await waitFor(() => {
      expect(screen.getByText('Quick-Launch Mode Active')).toBeInTheDocument();
      expect(screen.getByText(/Integrations__GoogleChatInbox__Enabled=true/)).toBeInTheDocument();
    });
  });

  it('preserves unsent draft text when send fails with 412 NOT_FOUND', async () => {
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url.endsWith('/api/v1/integrations/google-chat/status')) {
        return new Response(
          JSON.stringify({
            isEnabled: true,
            isConnected: true,
            status: 'Connected',
            googleEmail: 'user@gmail.com',
            grantedScopes: ['openid', 'email'],
            connectedAtUtc: '2026-12-06T00:00:00Z',
            accessTokenExpiresAtUtc: '2026-12-06T01:00:00Z'
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      if (url.includes('/api/v1/integrations/google-chat/spaces?')) {
        return new Response(
          JSON.stringify({
            spaces: [
              {
                spaceId: 'AAAA123',
                spaceName: 'spaces/AAAA123',
                displayName: 'IT Ops',
                spaceType: 'SPACE',
                hasUnread: false,
                lastActiveTimeUtc: '2026-12-06T01:00:00Z',
                lastReadTimeUtc: '2026-12-06T01:00:00Z'
              }
            ],
            unreadSpaceCount: 0,
            nextPageToken: null
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      if (url.includes('/spaces/AAAA123/messages') && (!init?.method || init.method === 'GET')) {
        return new Response(JSON.stringify({ spaceId: 'AAAA123', messages: [], nextPageToken: null }), {
          status: 200,
          headers: { 'Content-Type': 'application/json' }
        });
      }
      if (url.includes('/spaces/AAAA123/messages') && init?.method === 'POST') {
        return new Response(
          JSON.stringify({ detail: 'Failed to send Google Chat message. [NOT_FOUND]: Google Chat app not found.' }),
          { status: 412, headers: { 'Content-Type': 'application/problem+json' } }
        );
      }
      return new Response('{}', { status: 404 });
    });

    vi.stubGlobal('fetch', fetchMock);

    render(<FloatingGoogleChatWidget userDisplayName="Admin User" />);
    await waitFor(() => expect(screen.getByText('IT Ops')).toBeInTheDocument());
    fireEvent.click(screen.getByText('IT Ops'));
    await waitFor(() => expect(screen.getByLabelText('Message text')).toBeInTheDocument());

    const input = screen.getByLabelText('Message text') as HTMLInputElement;
    fireEvent.change(input, { target: { value: 'Keep this unsent draft' } });
    fireEvent.click(screen.getByRole('button', { name: 'Send' }));

    await waitFor(() => {
      expect(screen.getByRole('alert')).toHaveTextContent('Google Chat app not found');
    });
    expect(input.value).toBe('Keep this unsent draft');
  });
});
