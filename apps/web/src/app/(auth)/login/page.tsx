import { redirect } from 'next/navigation';
import { resolveServerSession } from '@/lib/auth/session.server';
import { sanitizeReturnToPath } from '@/features/identity/auth/api/auth.client';
import { GoogleLoginCard } from '@/features/identity/auth/components/google-login-card';

export default async function LoginPage({
  searchParams
}: {
  readonly searchParams: Promise<{ returnTo?: string; reason?: string }>;
}) {
  const params = await searchParams;
  const safeReturnTo = sanitizeReturnToPath(params.returnTo);

  // Immediately skip login screen if a verified active session already exists
  const existingSession = await resolveServerSession();
  if (existingSession?.isAuthenticated) {
    redirect(safeReturnTo);
  }

  return (
    <main
      style={{
        minBlockSize: '100dvh',
        display: 'grid',
        placeItems: 'center',
        padding: '2rem 1.25rem'
      }}
    >
      <div style={{ inlineSize: '100%', maxInlineSize: '26rem' }}>
        <header style={{ textAlign: 'center', marginBlockEnd: '1.5rem' }}>
          <h1
            id="main-heading"
            tabIndex={-1}
            style={{
              margin: 0,
              fontSize: '1.5rem',
              fontWeight: 600,
              letterSpacing: '-0.02em'
            }}
          >
            Sign in to EduQuest
          </h1>
          <p style={{ margin: '0.5rem 0 0', color: 'var(--text-muted)', fontSize: '0.9375rem' }}>
            Use your authorized organization Google Workspace account.
          </p>
        </header>

        <GoogleLoginCard
          returnTo={safeReturnTo}
          reason={params.reason}
          googleClientId={process.env.NEXT_PUBLIC_GOOGLE_CLIENT_ID ?? ''}
        />
      </div>
    </main>
  );
}