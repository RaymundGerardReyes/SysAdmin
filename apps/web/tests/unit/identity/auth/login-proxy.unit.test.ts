// @vitest-environment node
import { NextRequest } from 'next/server';
import { afterEach, expect, it, vi } from 'vitest';
import { POST } from '@/app/api/[...path]/route';

afterEach(() => {
  vi.unstubAllGlobals();
  vi.unstubAllEnvs();
});

function login(operation = 'complete-login') {
  const path = ['v1', 'auth', 'google', operation];
  const request = new NextRequest('http://localhost:3000/api/' + path.join('/'), {
    method: 'POST',
    body: JSON.stringify({ idToken: 'test' })
  });
  return POST(request, { params: Promise.resolve({ path }) });
}

it('does not send login tokens to a default port without development configuration', async () => {
  vi.stubEnv('NODE_ENV', 'development');
  vi.stubEnv('EDUQUEST_API_BASE_URL', '');
  const upstream = vi.fn();
  vi.stubGlobal('fetch', upstream);
  expect((await login()).status).toBe(503);
  expect(upstream).not.toHaveBeenCalled();
});

it.each(['complete-login', 'bind-first-login'])('routes %s to the configured API', async operation => {
  vi.stubEnv('EDUQUEST_API_BASE_URL', 'http://127.0.0.1:8085');
  const upstream = vi.fn(async (_url: URL) =>
    Response.json({ errorCode: 'GOOGLE_OIDC_INVALID' }, { status: 401 }));
  vi.stubGlobal('fetch', upstream);
  const response = await login(operation);
  expect(upstream.mock.calls[0][0].href).toBe('http://127.0.0.1:8085/api/v1/auth/google/' + operation);
  expect(response.status).toBe(401);
  expect(await response.json()).toMatchObject({ errorCode: 'GOOGLE_OIDC_INVALID' });
});

it('reports an offline API as a service failure', async () => {
  vi.stubEnv('EDUQUEST_API_BASE_URL', 'http://127.0.0.1:8085');
  vi.stubGlobal('fetch', vi.fn().mockRejectedValue(new TypeError('fetch failed')));
  const response = await login();
  expect(response.status).toBe(503);
  expect(await response.json()).toMatchObject({ errorCode: 'API_UNREACHABLE' });
});
