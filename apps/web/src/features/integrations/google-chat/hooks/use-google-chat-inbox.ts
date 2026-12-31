'use client';

import { useCallback, useEffect, useRef, useState } from 'react';
import {
  connectGoogleChatInbox,
  disconnectGoogleChatInbox,
  getGoogleChatStatus,
  listGoogleChatMessages,
  listGoogleChatSpaces,
  markGoogleChatSpaceRead,
  sendGoogleChatMessage,
  type GoogleChatConnectionStatus,
  type GoogleChatMessage,
  type GoogleChatSpace
} from '../api/google-chat-inbox.client';

export function useGoogleChatInbox(isOpen: boolean) {
  const [status, setStatus] = useState<GoogleChatConnectionStatus | null>(null);
  const [spaces, setSpaces] = useState<readonly GoogleChatSpace[]>([]);
  const [unreadCount, setUnreadCount] = useState(0);
  const [activeSpace, setActiveSpace] = useState<GoogleChatSpace | null>(null);
  const [messages, setMessages] = useState<readonly GoogleChatMessage[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [isSending, setIsSending] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);

  const generation = useRef(0);
  const account = useRef<string | null>(null);
  const selected = useRef<string | null>(null);
  const [drafts, setDrafts] = useState(new Map<string, string>());
  const [ownSender, setOwnSender] = useState('');
  const [sentNames, setSentNames] = useState(new Set<string>());

  const changeSpace = useCallback((space: GoogleChatSpace | null) => {
    generation.current++;
    selected.current = space?.spaceId ?? null;
    setActiveSpace(space);
    setMessages([]);
    setIsLoading(false);
    setErrorMessage(null);
  }, []);

  const resetAccount = useCallback((email: string | null) => {
    account.current = email;
    changeSpace(null);
    setSpaces([]);
    setUnreadCount(0);
    setDrafts(new Map());
    setSentNames(new Set());
    setOwnSender('');
  }, [changeSpace]);

  const refreshStatusAndSpaces = useCallback(async () => {
    setIsLoading(true);
    try {
      const nextStatus = await getGoogleChatStatus();
      const email = nextStatus.isConnected ? nextStatus.googleEmail : null;
      if (email !== account.current || !nextStatus.isConnected) resetAccount(email);
      setStatus(nextStatus);
      if (nextStatus.isEnabled && nextStatus.isConnected) {
        const page = await listGoogleChatSpaces(25);
        setSpaces(page.spaces);
        setUnreadCount(page.unreadSpaceCount);
      }
      setErrorMessage(null);
    } catch (err) {
      setErrorMessage(err instanceof Error ? err.message : 'Unable to load Google Chat status.');
    } finally {
      setIsLoading(false);
    }
  }, [resetAccount]);

  const refreshMessages = useCallback(async (space: GoogleChatSpace) => {
    const request = ++generation.current;
    setIsLoading(true);
    try {
      const page = await listGoogleChatMessages(space.spaceId, 30);
      if (generation.current !== request || page.spaceId !== space.spaceId) return;
      setMessages(page.messages);
      setErrorMessage(null);
      if (space.hasUnread) {
        await markGoogleChatSpaceRead(space.spaceId);
        if (generation.current !== request) return;
        setActiveSpace({ ...space, hasUnread: false });
        setSpaces((prev) => prev.map((s) => (s.spaceId === space.spaceId ? { ...s, hasUnread: false } : s)));
        setUnreadCount((prev) => Math.max(0, prev - 1));
      }
    } catch (err) {
      if (generation.current === request) setErrorMessage(err instanceof Error ? err.message : 'Unable to load messages.');
    } finally {
      if (generation.current === request) setIsLoading(false);
    }
  }, []);

  const refreshActiveView = useCallback(async () => {
    if (activeSpace && status?.isEnabled && status.isConnected) {
      await refreshMessages(activeSpace);
    } else {
      await refreshStatusAndSpaces();
    }
  }, [activeSpace, status?.isEnabled, status?.isConnected, refreshMessages, refreshStatusAndSpaces]);

  const refreshActiveViewRef = useRef(refreshActiveView);
  refreshActiveViewRef.current = refreshActiveView;

  useEffect(() => {
    void refreshStatusAndSpaces();
  }, [refreshStatusAndSpaces]);

  useEffect(() => {
    if (isOpen) {
      void refreshActiveViewRef.current();
    }
  }, [isOpen]);

  useEffect(() => {
    if (!status?.isEnabled || !status.isConnected) return;
    const intervalMs = isOpen ? 10_000 : 45_000;
    const id = window.setInterval(() => {
      if (document.visibilityState === 'hidden') return;
      if (isOpen && activeSpace) {
        void refreshMessages(activeSpace);
      } else {
        void refreshStatusAndSpaces();
      }
    }, intervalMs);
    return () => window.clearInterval(id);
  }, [isOpen, activeSpace, status?.isEnabled, status?.isConnected, refreshMessages, refreshStatusAndSpaces]);

  const handleConnectWithCode = useCallback(async (code: string) => {
    setIsLoading(true);
    setErrorMessage(null);
    try {
      const next = await connectGoogleChatInbox(code);
      resetAccount(next.googleEmail);
      setStatus(next);
      const page = await listGoogleChatSpaces(25);
      setSpaces(page.spaces);
      setUnreadCount(page.unreadSpaceCount);
    } catch (err) {
      setErrorMessage(err instanceof Error ? err.message : 'Failed to connect Google Chat.');
    } finally {
      setIsLoading(false);
    }
  }, [resetAccount]);

  const handleDisconnect = useCallback(async () => {
    setIsLoading(true);
    setErrorMessage(null);
    try {
      await disconnectGoogleChatInbox();
      setStatus((prev) => (prev ? { ...prev, isConnected: false, status: 'Disconnected', googleEmail: null } : prev));
      resetAccount(null);
    } catch (err) {
      setErrorMessage(err instanceof Error ? err.message : 'Failed to disconnect Google Chat.');
    } finally {
      setIsLoading(false);
    }
  }, [resetAccount]);

  const openSpace = useCallback(
    (space: GoogleChatSpace) => {
      changeSpace(space);
      void refreshMessages(space);
    },
    [changeSpace, refreshMessages]
  );

  const sendMessage = useCallback(
    async (text: string): Promise<boolean> => {
      if (!activeSpace || !text.trim()) return false;
      const email = account.current;
      const id = activeSpace.spaceId;
      setIsSending(true);
      setErrorMessage(null);
      try {
        const sent = await sendGoogleChatMessage(activeSpace.spaceId, text.trim());
        if (account.current !== email) return false;
        setDrafts(prev => {
          if (prev.get(id) !== text) return prev;
          const next = new Map(prev);
          next.delete(id);
          return next;
        });
        if (sent.messageName) setSentNames(prev => new Set(prev).add(sent.messageName));
        if (/^users\/\d+$/.test(sent.senderName)) setOwnSender(sent.senderName);
        if (selected.current === id) {
          generation.current++;
          setIsLoading(false);
          setMessages(prev => prev.some(m => m.messageName === sent.messageName) ? prev : [...prev, sent]);
        }
        return true;
      } catch (err) {
        if (selected.current === id && account.current === email)
          setErrorMessage(err instanceof Error ? err.message : 'Failed to send message.');
        return false;
      } finally {
        setIsSending(false);
      }
    },
    [activeSpace]
  );

  return {
    status,
    spaces,
    unreadCount,
    activeSpace,
    messages,
    isLoading,
    isSending,
    errorMessage,
    setActiveSpace: changeSpace,
    draft: activeSpace ? drafts.get(activeSpace.spaceId) ?? '' : '',
    setDraft: (text: string) => {
      if (activeSpace) setDrafts(prev => new Map(prev).set(activeSpace.spaceId, text));
    },
    isOwn: (msg: GoogleChatMessage) => sentNames.has(msg.messageName) ||
      Boolean(ownSender && msg.senderName === ownSender),
    openSpace,
    sendMessage,
    handleConnectWithCode,
    handleDisconnect,
    refreshActiveView
  };
}
