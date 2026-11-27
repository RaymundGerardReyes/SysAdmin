import { NextResponse, type NextRequest } from 'next/server';

const PUBLIC_PATHS = ['/login', '/api/health'];

export function middleware(request: NextRequest) {
  const { pathname } = request.nextUrl;

  if (
    pathname.startsWith('/_next') ||
    pathname.startsWith('/favicon') ||
    PUBLIC_PATHS.some((p) => pathname === p || pathname.startsWith(`${p}/`))
  ) {
    return NextResponse.next();
  }

  const devBypass = process.env.EDUQUEST_DEV_BYPASS_SESSION === 'true';
  const sessionId = request.cookies.get('eq_session_id')?.value;
  const cfAssertion = request.headers.get('cf-access-jwt-assertion');

  // Fail-closed route guard: require active session cookie or Cloudflare Zero-Trust assertion
  if (!devBypass && !sessionId && !cfAssertion) {
    const loginUrl = new URL('/login', request.url);
    const safeReturnTo = pathname.startsWith('/') && !pathname.startsWith('//') ? pathname : '/overview';
    loginUrl.searchParams.set('returnTo', safeReturnTo);
    return NextResponse.redirect(loginUrl);
  }

  const response = NextResponse.next();
  if (!request.headers.has('x-correlation-id')) {
    response.headers.set('X-Correlation-Id', crypto.randomUUID());
  }
  return response;
}

export const config = {
  matcher: ['/((?!_next/static|_next/image|favicon.ico).*)']
};
