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
    <main className="grid min-h-dvh place-items-center bg-surface-canvas px-5 py-8">
      <PageEntrance className="w-full max-w-[26rem]">
        <header className="mb-6 text-center">
          <span
            aria-hidden="true"
            className="mx-auto mb-3 grid h-11 w-11 place-items-center rounded-xl bg-brand-accent text-sm font-bold tracking-tight text-white shadow-sm"
          >
            EQ
          </span>
          <h1
            id="main-heading"
            tabIndex={-1}
            className="m-0 text-2xl font-semibold tracking-tight text-text-primary"
          >
            Sign in to EduQuest
          </h1>
          <p className="mt-2 mb-0 text-sm text-text-muted">
            Use your authorized organization Google Workspace account.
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
