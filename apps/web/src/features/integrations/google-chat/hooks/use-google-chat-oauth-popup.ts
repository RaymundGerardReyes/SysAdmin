'use client';

import { useCallback, useState } from 'react';

const GOOGLE_CHAT_SCOPES = [
  'openid',
  'email',
  'https://www.googleapis.com/auth/chat.spaces.readonly',
  'https://www.googleapis.com/auth/chat.messages.readonly',
  'https://www.googleapis.com/auth/chat.messages.create',
  'https://www.googleapis.com/auth/chat.memberships.readonly',
  'https://www.googleapis.com/auth/chat.users.readstate'
].join(' ');

interface GisCodeClient {
  requestCode: () => void;
}

interface GisWindow {
  google?: {
    accounts?: {
      oauth2?: {
        initCodeClient: (config: {
          client_id: string;
          scope: string;
          ux_mode: 'popup';
          access_type?: 'offline';
          prompt?: string;
          callback: (response: { code?: string; error?: string; error_description?: string }) => void;
          error_callback?: (error: { type?: string; message?: string }) => void;
        }) => GisCodeClient;
      };
    };
  };
}

function waitForGisOAuth2(timeoutMs = 8000): Promise<void> {
  const w = window as unknown as GisWindow;
  if (w.google?.accounts?.oauth2?.initCodeClient) return Promise.resolve();

  return new Promise((resolve, reject) => {
    const start = Date.now();
    const timer = window.setInterval(() => {
      if (w.google?.accounts?.oauth2?.initCodeClient) {
        window.clearInterval(timer);
        resolve();
        return;
      }
      if (Date.now() - start >= timeoutMs) {
        window.clearInterval(timer);
        reject(new Error('Google Identity Services did not initialize in time. Allow accounts.google.com and retry.'));
      }
    }, 80);
  });
}

function loadGisScript(): Promise<void> {
  if (typeof window === 'undefined') return Promise.reject(new Error('Browser required.'));
  const w = window as unknown as GisWindow;
  if (w.google?.accounts?.oauth2?.initCodeClient) return Promise.resolve();

  const existing = document.querySelector<HTMLScriptElement>('script[src="https://accounts.google.com/gsi/client"]');
  if (existing) {
    return waitForGisOAuth2();
  }

  return new Promise((resolve, reject) => {
    const script = document.createElement('script');
    script.src = 'https://accounts.google.com/gsi/client';
    script.async = true;
    script.defer = true;
    script.onload = () => {
      void waitForGisOAuth2().then(resolve, reject);
    };
    script.onerror = () => reject(new Error('Failed to load Google Identity Services. Check network or content blockers.'));
    document.head.appendChild(script);
  });
}

export function useGoogleChatOAuthPopup(configuredClientId?: string) {
  const [isLaunching, setIsLaunching] = useState(false);

  const requestAuthorizationCode = useCallback(async (): Promise<string> => {
    const clientId = configuredClientId?.trim() ||
      process.env.NEXT_PUBLIC_GOOGLE_CHAT_CLIENT_ID?.trim() ||
      process.env.NEXT_PUBLIC_GOOGLE_CLIENT_ID?.trim();
    if (!clientId) {
      throw new Error('Google Chat OAuth client ID is missing. Check NEXT_PUBLIC_GOOGLE_CHAT_CLIENT_ID.');
    }

    setIsLaunching(true);
    try {
      await loadGisScript();
      const oauth2 = (window as unknown as GisWindow).google?.accounts?.oauth2;
      if (!oauth2?.initCodeClient) {
        throw new Error('Google OAuth popup client is unavailable.');
      }

      return await new Promise<string>((resolve, reject) => {
        const originHelp = `Add ${window.location.origin} to Authorized JavaScript origins for Google Chat OAuth client ${clientId} in Google Cloud Console.`;
        const client = oauth2.initCodeClient({
          client_id: clientId,
          scope: GOOGLE_CHAT_SCOPES,
          ux_mode: 'popup',
          access_type: 'offline',
          prompt: 'consent',
          callback: (resp) => {
            if (resp.error) {
              reject(new Error(resp.error === 'origin_mismatch' ? originHelp : resp.error_description || resp.error));
              return;
            }
            if (!resp.code) {
              reject(new Error('Google did not return an authorization code.'));
              return;
            }
            resolve(resp.code);
          },
          error_callback: (err) => {
            const msg =
              err.type === 'popup_closed'
                ? `Google Chat authorization did not finish. Did Google show origin_mismatch? ${originHelp}`
                : err.type === 'popup_failed_to_open'
                  ? 'Popup was blocked by your browser. Allow popups for this site and retry.'
                  : err.message || 'Google sign-in popup failed.';
            reject(new Error(msg));
          }
        });
        client.requestCode();
      });
    } finally {
      setIsLaunching(false);
    }
  }, [configuredClientId]);

  return { isLaunching, requestAuthorizationCode };
}
