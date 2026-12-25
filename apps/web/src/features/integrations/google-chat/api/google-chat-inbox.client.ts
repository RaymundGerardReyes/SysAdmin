import { browserApiFetch } from '@/lib/api/browser-client';

export interface GoogleChatConnectionStatus {
  readonly isEnabled: boolean;
  readonly isConnected: boolean;
  readonly status: string;
  readonly googleEmail: string | null;
  readonly grantedScopes: readonly string[];
  readonly connectedAtUtc: string | null;
  readonly accessTokenExpiresAtUtc: string | null;
}

export interface GoogleChatSpace {
  readonly spaceId: string;
  readonly spaceName: string;
  readonly displayName: string;
  readonly spaceType: string;
  readonly hasUnread: boolean;
  readonly lastActiveTimeUtc: string | null;
  readonly lastReadTimeUtc: string | null;
  readonly counterpartyUserResourceName?: string | null;
}

export interface GoogleChatMessage {
  readonly messageName: string;
  readonly senderName: string;
  readonly senderDisplayName: string;
  readonly text: string;
  readonly createTimeUtc: string;
  readonly threadName: string | null;
}

export interface GoogleChatSpacesPage {
  readonly spaces: readonly GoogleChatSpace[];
  readonly unreadSpaceCount: number;
  readonly nextPageToken: string | null;
}

export interface GoogleChatMessagesPage {
  readonly spaceId: string;
  readonly messages: readonly GoogleChatMessage[];
  readonly nextPageToken: string | null;
}

export function getGoogleChatStatus(): Promise<GoogleChatConnectionStatus> {
  return browserApiFetch<GoogleChatConnectionStatus>('/api/v1/integrations/google-chat/status');
}

export function connectGoogleChatInbox(authorizationCode: string): Promise<GoogleChatConnectionStatus> {
  return browserApiFetch<GoogleChatConnectionStatus>('/api/v1/integrations/google-chat/connect', {
    method: 'POST',
    headers: { 'X-Requested-With': 'XmlHttpRequest' },
    body: { authorizationCode },
    idempotencyPrefix: 'gchat-connect'
  });
}

export function disconnectGoogleChatInbox(): Promise<{ wasConnected: boolean; processedAtUtc: string }> {
  return browserApiFetch<{ wasConnected: boolean; processedAtUtc: string }>(
    '/api/v1/integrations/google-chat/connection',
    { method: 'DELETE', idempotencyPrefix: 'gchat-disconnect' }
  );
}

export function listGoogleChatSpaces(pageSize = 25, pageToken?: string): Promise<GoogleChatSpacesPage> {
  const qs = new URLSearchParams({ pageSize: String(pageSize) });
  if (pageToken) qs.set('pageToken', pageToken);
  return browserApiFetch<GoogleChatSpacesPage>(`/api/v1/integrations/google-chat/spaces?${qs.toString()}`);
}

export function listGoogleChatMessages(
  spaceId: string,
  pageSize = 30,
  pageToken?: string
): Promise<GoogleChatMessagesPage> {
  const qs = new URLSearchParams({ pageSize: String(pageSize) });
  if (pageToken) qs.set('pageToken', pageToken);
  return browserApiFetch<GoogleChatMessagesPage>(
    `/api/v1/integrations/google-chat/spaces/${encodeURIComponent(spaceId)}/messages?${qs.toString()}`
  );
}

export function sendGoogleChatMessage(
  spaceId: string,
  text: string,
  threadName?: string | null
): Promise<GoogleChatMessage> {
  return browserApiFetch<GoogleChatMessage>(
    `/api/v1/integrations/google-chat/spaces/${encodeURIComponent(spaceId)}/messages`,
    {
      method: 'POST',
      body: { text, threadName: threadName ?? null },
      idempotencyPrefix: 'gchat-send'
    }
  );
}

export function markGoogleChatSpaceRead(spaceId: string, readTimeUtc?: string): Promise<{ spaceId: string; lastReadTimeUtc: string }> {
  return browserApiFetch<{ spaceId: string; lastReadTimeUtc: string }>(
    `/api/v1/integrations/google-chat/spaces/${encodeURIComponent(spaceId)}/read-state`,
    {
      method: 'POST',
      body: { readTimeUtc: readTimeUtc ?? new Date().toISOString() },
      idempotencyPrefix: 'gchat-read'
    }
  );
}
