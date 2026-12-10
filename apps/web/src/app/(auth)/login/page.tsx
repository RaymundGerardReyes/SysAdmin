import { redirect } from 'next/navigation';
import { resolveServerSession } from '@/lib/auth/session.server';
import { sanitizeReturnToPath } from '@/features/identity/auth/api/auth.client';
import { GoogleLoginCard } from '@/features/identity/auth/components/google-login-card';
import { PageEntrance } from '@/components/motion/page-entrance';

export default async function LoginPage({
  searchParams
}: {
  readonly searchParams: Promise<{ returnTo?: string; reason?: string }>;
}) {
  const params = await searchParams;
  const safeReturnTo = sanitizeReturnToPath(params.returnTo);

  const existingSession = await resolveServerSession();
  if (existingSession?.isAuthenticated) {
    redirect(safeReturnTo);
  }

  return (
    <main id="main-content" tabIndex={-1} className="eq-login">
      <PageEntrance className="eq-panel eq-login-card">
        <header className="eq-login-header">
          <span
            aria-hidden="true"
            className="eq-login-mark"
          >
            EQ
          </span>
          <h1
            id="main-heading"
            tabIndex={-1}
            className="text-[1.625rem] leading-tight font-bold tracking-tight text-text-primary sm:text-[2rem]"
          >
            Sign in to EduQuest
          </h1>
          <p className="mt-2 max-w-[33ch] text-sm leading-relaxed text-text-muted">
            Use your organization’s Google Workspace account.
          </p>
        </header>

        <GoogleLoginCard
          returnTo={safeReturnTo}
          reason={params.reason}
          googleClientId={process.env.NEXT_PUBLIC_GOOGLE_CLIENT_ID ?? ''}
        />
      </PageEntrance>
    </main>
  );
}
