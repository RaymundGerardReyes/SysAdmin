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

  const refreshStatusAndSpaces = useCallback(async () => {
    setIsLoading(true);
    try {
      const nextStatus = await getGoogleChatStatus();
      setStatus(nextStatus);
      if (nextStatus.isEnabled && nextStatus.isConnected) {
        const page = await listGoogleChatSpaces(25);
        setSpaces(page.spaces);
        setUnreadCount(page.unreadSpaceCount);
      } else {
        setSpaces([]);
        setUnreadCount(0);
        setActiveSpace(null);
        setMessages([]);
      }
      setErrorMessage(null);
    } catch (err) {
      setErrorMessage(err instanceof Error ? err.message : 'Unable to load Google Chat status.');
    } finally {
      setIsLoading(false);
    }
  }, []);

  const refreshMessages = useCallback(async (space: GoogleChatSpace) => {
    setIsLoading(true);
    try {
      const page = await listGoogleChatMessages(space.spaceId, 30);
      setMessages(page.messages);
      setErrorMessage(null);
      if (space.hasUnread) {
        await markGoogleChatSpaceRead(space.spaceId);
        setSpaces((prev) => prev.map((s) => (s.spaceId === space.spaceId ? { ...s, hasUnread: false } : s)));
        setUnreadCount((prev) => Math.max(0, prev - 1));
      }
    } catch (err) {
      setErrorMessage(err instanceof Error ? err.message : 'Unable to load messages.');
    } finally {
      setIsLoading(false);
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
      setStatus(next);
      const page = await listGoogleChatSpaces(25);
      setSpaces(page.spaces);
      setUnreadCount(page.unreadSpaceCount);
    } catch (err) {
      setErrorMessage(err instanceof Error ? err.message : 'Failed to connect Google Chat.');
    } finally {
      setIsLoading(false);
    }
  }, []);

  const handleDisconnect = useCallback(async () => {
    setIsLoading(true);
    setErrorMessage(null);
    try {
      await disconnectGoogleChatInbox();
      setStatus((prev) => (prev ? { ...prev, isConnected: false, status: 'Disconnected', googleEmail: null } : prev));
      setSpaces([]);
      setUnreadCount(0);
      setActiveSpace(null);
      setMessages([]);
    } catch (err) {
      setErrorMessage(err instanceof Error ? err.message : 'Failed to disconnect Google Chat.');
    } finally {
      setIsLoading(false);
    }
  }, []);

  const openSpace = useCallback(
    (space: GoogleChatSpace) => {
      setActiveSpace(space);
      void refreshMessages(space);
    },
    [refreshMessages]
  );

  const sendMessage = useCallback(
    async (text: string): Promise<boolean> => {
      if (!activeSpace || !text.trim()) return false;
      setIsSending(true);
      setErrorMessage(null);
      try {
        const sent = await sendGoogleChatMessage(activeSpace.spaceId, text.trim());
        setMessages((prev) => [...prev, sent]);
        return true;
      } catch (err) {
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
    setActiveSpace,
    openSpace,
    sendMessage,
    handleConnectWithCode,
    handleDisconnect,
    refreshActiveView
  };
}
