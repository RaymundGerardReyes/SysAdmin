'use client';

import { useCallback, useEffect, useRef, useState } from 'react';

export interface GoogleCredentialResponse {
  credential?: string;
  select_by?: string;
}

interface GoogleAccountsIdApi {
  initialize: (config: {
    client_id: string;
    callback: (response: GoogleCredentialResponse) => void;
    auto_select?: boolean;
    cancel_on_tap_outside?: boolean;
    ux_mode?: 'popup' | 'redirect';
  }) => void;
  renderButton: (
    parent: HTMLElement,
    options: {
      theme?: 'outline' | 'filled_blue' | 'filled_black';
      size?: 'large' | 'medium' | 'small';
      text?: 'signin_with' | 'signup_with' | 'continue_with' | 'signin';
      shape?: 'rectangular' | 'pill' | 'circle' | 'square';
      logo_alignment?: 'left' | 'center';
      width?: number;
    }
  ) => void;
  cancel?: () => void;
}

declare global {
  interface Window {
    google?: {
      accounts?: {
        id?: GoogleAccountsIdApi;
      };
    };
  }
}

export type GisLoadState = 'loading' | 'ready' | 'error';

export function useGoogleIdentityButton({
  googleClientId,
  active,
  explicitFirstTimeMode,
  onCredential,
  onError
}: {
  readonly googleClientId: string;
  readonly active: boolean;
  readonly explicitFirstTimeMode: boolean;
  readonly onCredential: (response: GoogleCredentialResponse) => void;
  readonly onError: (message: string) => void;
}) {
  const containerRef = useRef<HTMLDivElement | null>(null);
  const initialized = useRef<{
    api: GoogleAccountsIdApi;
    clientId: string;
    callback: typeof onCredential;
  } | null>(null);
  const rendered = useRef<{
    container: HTMLDivElement;
    width: number;
    firstTime: boolean;
  } | null>(null);
  const [gisState, setGisState] = useState<GisLoadState>(googleClientId ? 'loading' : 'error');

  const renderGoogleButton = useCallback(() => {
    const gis = window.google?.accounts?.id;
    const container = containerRef.current;
    if (!active || !googleClientId || !gis || !container) return;

    const previousIdentity = initialized.current;
    const needsInitialization = previousIdentity?.api !== gis ||
      previousIdentity.clientId !== googleClientId || previousIdentity.callback !== onCredential;

    const containerWidth = Math.min(container.clientWidth || 240, 400);
    const previousButton = rendered.current;
    if (!needsInitialization && previousButton?.container === container &&
      previousButton.width === containerWidth && previousButton.firstTime === explicitFirstTimeMode) {
      return;
    }

    if (needsInitialization) {
      gis.initialize({
        client_id: googleClientId,
        callback: onCredential,
        auto_select: false,
        cancel_on_tap_outside: true,
        ux_mode: 'popup'
      });
      initialized.current = { api: gis, clientId: googleClientId, callback: onCredential };
    }

    container.replaceChildren();
    gis.renderButton(container, {
      theme: 'outline',
      size: 'large',
      text: explicitFirstTimeMode ? 'signin_with' : 'continue_with',
      shape: 'rectangular',
      logo_alignment: 'left',
      width: containerWidth
    });
    rendered.current = { container, width: containerWidth, firstTime: explicitFirstTimeMode };
    setGisState('ready');
  }, [active, explicitFirstTimeMode, googleClientId, onCredential]);

  useEffect(() => {
    const container = containerRef.current;
    if (!active || !container || typeof ResizeObserver === 'undefined') return;

    const observer = new ResizeObserver(renderGoogleButton);
    observer.observe(container);
    return () => observer.disconnect();
  }, [active, renderGoogleButton]);

  useEffect(() => {
    if (!active || !googleClientId) return;

    if (window.google?.accounts?.id && containerRef.current) {
      renderGoogleButton();
      return;
    }

    let attempts = 0;
    const intervalId = window.setInterval(() => {
      attempts += 1;
      if (window.google?.accounts?.id && containerRef.current) {
        window.clearInterval(intervalId);
        renderGoogleButton();
        return;
      }
      if (attempts >= 40) {
        window.clearInterval(intervalId);
        setGisState((prev) => (prev === 'ready' ? prev : 'error'));
        onError(
          'Google Sign-In timed out while loading accounts.google.com. Check your network or content blocker and retry.'
        );
      }
    }, 200);

    return () => window.clearInterval(intervalId);
  }, [active, googleClientId, onError, renderGoogleButton]);

  return { containerRef, gisState, setGisState, renderGoogleButton };
}
