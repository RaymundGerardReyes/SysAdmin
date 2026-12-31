import { act, renderHook, waitFor } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import { useGoogleChatInbox } from '@/features/integrations/google-chat/hooks/use-google-chat-inbox';
import type { GoogleChatSpace } from '@/features/integrations/google-chat/api/google-chat-inbox.client';

function space(spaceId: string): GoogleChatSpace {
  return {
    spaceId, displayName: spaceId, spaceName: 'spaces/' + spaceId, spaceType: 'SPACE',
    hasUnread: false, lastActiveTimeUtc: null, lastReadTimeUtc: null
  };
}

function deferredResponse() {
  let resolve!: (response: Response) => void;
  const promise = new Promise<Response>(done => { resolve = done; });
  return { promise, resolve };
}

afterEach(() => vi.unstubAllGlobals());

it('isolates drafts, late reads and pending sends across spaces', async () => {
  const delayed = deferredResponse();
  const sent = deferredResponse();
  let reads = 0;
  vi.stubGlobal('fetch', vi.fn(async (input: string, init: RequestInit) => {
    if (input.endsWith('/status')) return Response.json({
      isEnabled: true, isConnected: true, googleEmail: 'admin@example.test'
    });
    if (input.includes('/spaces?')) return Response.json({ spaces: [space('a'), space('b')], unreadSpaceCount: 0 });
    if (init.method === 'POST') return sent.promise;
    if (input.includes('/a/messages') && ++reads === 1) return delayed.promise;
    return Response.json({ spaceId: input.includes('/a/') ? 'a' : 'b', messages: [] });
  }));
  const { result, rerender } = renderHook((open: boolean) => useGoogleChatInbox(open), { initialProps: false });
  await waitFor(() => expect(result.current.spaces).toHaveLength(2));
  rerender(true);
  await waitFor(() => expect(result.current.isLoading).toBe(false));
  act(() => result.current.openSpace(space('a')));
  act(() => result.current.setDraft('private draft'));
  act(() => result.current.openSpace(space('b')));
  expect(result.current.draft).toBe('');
  await act(async () => delayed.resolve(Response.json({ spaceId: 'a', messages: [{ text: 'private' }] })));
  expect(result.current.messages).toHaveLength(0);
  expect(reads).toBe(1);
  await act(async () => result.current.openSpace(space('a')));
  expect(result.current.draft).toBe('private draft');
  let pending!: Promise<boolean>;
  act(() => { pending = result.current.sendMessage(result.current.draft); });
  act(() => result.current.setDraft('new typing'));
  await act(async () => result.current.openSpace(space('b')));
  await act(async () => {
    sent.resolve(Response.json({ messageName: 'm1', senderName: 'users/1', text: 'private draft' }));
    await pending;
  });
  expect(result.current.messages).toHaveLength(0);
  await act(async () => result.current.openSpace(space('a')));
  expect(result.current.draft).toBe('new typing');
});
