import { NextResponse, type NextRequest } from 'next/server';

const PUBLIC_PAGE_PATHS = ['/login'];
const PUBLIC_API_PATHS = [
  '/api/health',
  '/api/v1/auth/google/complete-login',
  '/api/v1/auth/google/bind-first-login'
];

function isPublicPath(pathname: string): boolean {
  return [...PUBLIC_PAGE_PATHS, ...PUBLIC_API_PATHS].some(
    (p) => pathname === p || pathname.startsWith(`${p}/`)
  );
}

export function middleware(request: NextRequest) {
  const { pathname, search } = request.nextUrl;

  if (pathname.startsWith('/_next') || pathname.startsWith('/favicon')) {
    return NextResponse.next();
  }

  const correlationId = request.headers.get('x-correlation-id') ?? crypto.randomUUID();
  const requestHeaders = new Headers(request.headers);
  requestHeaders.set('x-correlation-id', correlationId);

  if (isPublicPath(pathname)) {
    const publicResponse = NextResponse.next({ request: { headers: requestHeaders } });
    publicResponse.headers.set('X-Correlation-Id', correlationId);
    return publicResponse;
  }

  const devBypass =
    process.env.NODE_ENV !== 'production' && process.env.EDUQUEST_DEV_BYPASS_SESSION === 'true';
  const sessionId = request.cookies.get('eq_session_id')?.value;
  const cfAssertion = request.headers.get('cf-access-jwt-assertion');

  // Fail-closed route guard: require active session cookie or Cloudflare Zero-Trust assertion
  if (!devBypass && !sessionId && !cfAssertion) {
    // Never redirect API fetch calls to HTML /login - return structured 401 JSON
    if (pathname.startsWith('/api/')) {
      return NextResponse.json(
        { code: 'UNAUTHENTICATED', message: 'Authentication required.' },
        { status: 401 }
      );
    }

    const loginUrl = new URL('/login', request.url);
    const fullPath = `${pathname}${search}`;
    const safeReturnTo =
      fullPath.startsWith('/') && !fullPath.startsWith('//') && !pathname.startsWith('/api/')
        ? fullPath
        : '/overview';
    loginUrl.searchParams.set('returnTo', safeReturnTo);
    return NextResponse.redirect(loginUrl);
  }

  const response = NextResponse.next({
    request: { headers: requestHeaders }
  });
  response.headers.set('X-Correlation-Id', correlationId);
  return response;
}

export const config = {
  matcher: ['/((?!_next/static|_next/image|favicon.ico).*)']
};
