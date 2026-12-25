import { headers, cookies } from 'next/headers';
import { createIdempotencyKey } from './idempotency';
import { translateProblemDetails, type TranslatedUiError } from './error-translator';

export interface ServerFetchResult<T> {
  readonly data: T | null;
  readonly error: TranslatedUiError | null;
}

export async function serverApiFetch<T>(
  apiPath: string,
  init: RequestInit & { idempotencyPrefix?: string } = {}
): Promise<ServerFetchResult<T>> {
  const baseUrl = process.env.EDUQUEST_API_BASE_URL ?? 'http://127.0.0.1:8080';
  const incomingHeaders = await headers();
  const cookieStore = await cookies();

  const outboundHeaders = new Headers(init.headers);
  outboundHeaders.set('Accept', 'application/json, application/problem+json');

  const cfAssertion = incomingHeaders.get('cf-access-jwt-assertion');
  if (cfAssertion) {
    outboundHeaders.set('Cf-Access-Jwt-Assertion', cfAssertion);
  }

  const sessionCookie = cookieStore.get('eq_session_id')?.value;
  if (sessionCookie) {
    outboundHeaders.set('X-EduQuest-Session-Id', sessionCookie);
  }

  const corr = incomingHeaders.get('x-correlation-id');
  if (corr) {
    outboundHeaders.set('X-Correlation-Id', corr);
  }

  const cfConnectingIp = incomingHeaders.get('cf-connecting-ip');
  if (cfConnectingIp) {
    outboundHeaders.set('CF-Connecting-IP', cfConnectingIp);
  }

  const userAgent = incomingHeaders.get('user-agent');
  if (userAgent) {
    outboundHeaders.set('User-Agent', userAgent);
  }

  const method = (init.method ?? 'GET').toUpperCase();
  if (method !== 'GET' && method !== 'HEAD' && !outboundHeaders.has('Idempotency-Key')) {
    outboundHeaders.set('Idempotency-Key', createIdempotencyKey(init.idempotencyPrefix ?? 'bff'));
  }

  try {
    const resp = await fetch(`${baseUrl}${apiPath}`, {
      ...init,
      method,
      headers: outboundHeaders,
      cache: 'no-store'
    });

    if (!resp.ok) {
      let errBody: unknown = null;
      try {
        errBody = await resp.json();
      } catch {
        errBody = { status: resp.status, detail: resp.statusText };
      }
      return { data: null, error: translateProblemDetails(errBody, resp.status) };
    }

    return { data: (await resp.json()) as T, error: null };
  } catch {
    return {
      data: null,
      error: translateProblemDetails(
        { status: 503, errorCode: 'API_UNREACHABLE', detail: 'Backend operational API is currently unreachable.' },
        503
      )
    };
  }
}
