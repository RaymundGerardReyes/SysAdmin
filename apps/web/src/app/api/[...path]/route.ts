import { NextRequest, NextResponse } from 'next/server';
import { apiBaseUrl, apiUnavailable } from '@/lib/api/upstream.server';

async function proxyToBackend(request: NextRequest, pathSegments: string[]): Promise<NextResponse> {
  const baseUrl = apiBaseUrl();
  if (!baseUrl) return NextResponse.json(apiUnavailable, { status: 503 });
  const upstreamUrl = new URL(`/api/${pathSegments.join('/')}${request.nextUrl.search}`, baseUrl);

  const outboundHeaders = new Headers();
  const copyHeaderNames = ['accept', 'content-type', 'idempotency-key', 'if-match', 'x-correlation-id', 'x-requested-with', 'cf-connecting-ip', 'user-agent'];
  for (const name of copyHeaderNames) {
    const val = request.headers.get(name);
    if (val) outboundHeaders.set(name, val);
  }

  const cfAssertion = request.headers.get('cf-access-jwt-assertion');
  if (cfAssertion) {
    outboundHeaders.set('Cf-Access-Jwt-Assertion', cfAssertion);
  }

  const sessionCookie = request.cookies.get('eq_session_id')?.value;
  if (sessionCookie) {
    outboundHeaders.set('X-EduQuest-Session-Id', sessionCookie);
  }

  const hasBody = request.method !== 'GET' && request.method !== 'HEAD';
  const bodyBuffer = hasBody ? await request.arrayBuffer() : undefined;

  const upstreamResponse = await fetch(upstreamUrl, {
    method: request.method,
    headers: outboundHeaders,
    body: bodyBuffer && bodyBuffer.byteLength > 0 ? bodyBuffer : undefined,
    cache: 'no-store'
  }).catch(() => null);
  if (!upstreamResponse) return NextResponse.json(apiUnavailable, { status: 503 });

  const responseBody = await upstreamResponse.arrayBuffer();
  const responseHeaders = new Headers();
  const contentType = upstreamResponse.headers.get('content-type');
  if (contentType) responseHeaders.set('content-type', contentType);
  const correlationId = upstreamResponse.headers.get('x-correlation-id');
  if (correlationId) responseHeaders.set('x-correlation-id', correlationId);
  const contentDisposition = upstreamResponse.headers.get('content-disposition');
  if (contentDisposition) responseHeaders.set('content-disposition', contentDisposition);
  const contentLength = upstreamResponse.headers.get('content-length');
  if (contentLength) responseHeaders.set('content-length', contentLength);

  const routeKeyPreview = pathSegments.join('/');
  if (
    routeKeyPreview.startsWith('v1/access/credential-releases/') &&
    routeKeyPreview.endsWith('/redeem') ||
    routeKeyPreview.endsWith('/purchase-request/renewal-summary') ||
    routeKeyPreview.startsWith('v1/reporting/exports/files/') ||
    routeKeyPreview.startsWith('v1/reporting/crm/')
  ) {
    responseHeaders.set('cache-control', 'no-store, no-cache, must-revalidate');
    responseHeaders.set('pragma', 'no-cache');
  }

  const nextResp = new NextResponse(
    upstreamResponse.status === 204 ? null : responseBody,
    { status: upstreamResponse.status, headers: responseHeaders }
  );

  const routeKey = pathSegments.join('/');

  // 1. Hydrate HttpOnly session cookie when Google OIDC login or first-time bind completes
  if (
    upstreamResponse.ok &&
    (routeKey === 'v1/auth/google/complete-login' ||
      routeKey === 'v1/auth/google/bind-first-login')
  ) {
    try {
      const parsed = JSON.parse(new TextDecoder().decode(responseBody)) as {
        sessionId?: string;
        expiresAtUtc?: string;
      };
      if (parsed.sessionId) {
        const parsedExpiry = parsed.expiresAtUtc ? new Date(parsed.expiresAtUtc) : undefined;
        const validExpiry =
          parsedExpiry && !Number.isNaN(parsedExpiry.getTime()) ? parsedExpiry : undefined;

        nextResp.cookies.set('eq_session_id', parsed.sessionId, {
          httpOnly: true,
          sameSite: 'lax',
          secure: process.env.NODE_ENV === 'production',
          path: '/',
          expires: validExpiry
        });
      }
    } catch {
      // Non-JSON upstream response; skip cookie hydration
    }
  }

  // 2. Clear stale session cookie on explicit sign-out/logout or 401 session check to prevent redirect loops
  if (
    ((upstreamResponse.ok || upstreamResponse.status === 401) &&
      routeKey === 'v1/identity/sessions/current/sign-out') ||
    (upstreamResponse.status === 401 && routeKey === 'v1/identity/sessions/current')
  ) {
    nextResp.cookies.set('eq_session_id', '', {
      httpOnly: true,
      sameSite: 'lax',
      secure: process.env.NODE_ENV === 'production',
      path: '/',
      maxAge: 0
    });
  }

  return nextResp;
}

export async function GET(req: NextRequest, ctx: { params: Promise<{ path: string[] }> }) {
  const { path } = await ctx.params;
  return proxyToBackend(req, path);
}

export async function POST(req: NextRequest, ctx: { params: Promise<{ path: string[] }> }) {
  const { path } = await ctx.params;
  return proxyToBackend(req, path);
}

export async function PUT(req: NextRequest, ctx: { params: Promise<{ path: string[] }> }) {
  const { path } = await ctx.params;
  return proxyToBackend(req, path);
}

export async function DELETE(req: NextRequest, ctx: { params: Promise<{ path: string[] }> }) {
  const { path } = await ctx.params;
  return proxyToBackend(req, path);
}
