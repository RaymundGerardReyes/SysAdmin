import { GoogleLoginCard } from '@/features/identity/auth/components/google-login-card';

export default async function LoginPage({
  searchParams
}: {
  readonly searchParams: Promise<{ returnTo?: string }>;
}) {
  const params = await searchParams;

  return (
    <main style={{ padding: '4rem 1.5rem' }}>
      <header style={{ textAlign: 'center', marginBlockEnd: '1.75rem' }}>
        <h1 id="main-heading" tabIndex={-1} style={{ margin: 0 }}>
          EduQuest Zero-Trust Sign In
        </h1>
        <p style={{ margin: '0.5rem 0 0', color: 'var(--text-muted)' }}>
          Authenticate via Cloudflare Access and Google Workspace OIDC identity binding.
        </p>
      </header>
      <GoogleLoginCard returnTo={params.returnTo} />
    </main>
  );
}
