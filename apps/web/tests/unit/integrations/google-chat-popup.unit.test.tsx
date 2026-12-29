import { act, renderHook } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import { useGoogleChatOAuthPopup } from '@/features/integrations/google-chat/hooks/use-google-chat-oauth-popup';

afterEach(() => {
  vi.unstubAllGlobals();
  vi.unstubAllEnvs();
});

it.each(['popup_closed', 'origin_mismatch'])('shows the current Chat origin after %s and allows retry', async error => {
  vi.stubEnv('NEXT_PUBLIC_GOOGLE_CLIENT_ID', 'login-client');
  vi.stubEnv('NEXT_PUBLIC_GOOGLE_CHAT_CLIENT_ID', 'chat-client');
  const initCodeClient = vi.fn(config => ({
    requestCode() {
      if (error === 'popup_closed') config.error_callback({ type: error });
      else config.callback({ error });
    }
  }));
  vi.stubGlobal('google', { accounts: { oauth2: { initCodeClient } } });
  const { result } = renderHook(() => useGoogleChatOAuthPopup());
  await act(async () => {
    await expect(result.current.requestAuthorizationCode()).rejects.toThrow(window.location.origin);
  });
  expect(initCodeClient).toHaveBeenCalledWith(expect.objectContaining({
    client_id: 'chat-client', ux_mode: 'popup'
  }));
  expect(result.current.isLaunching).toBe(false);
});
