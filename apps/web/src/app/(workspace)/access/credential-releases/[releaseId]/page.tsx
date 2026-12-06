import { CredentialRevealPanel } from '@/features/access/credentials/components/credential-reveal-panel';

export default async function CredentialReleasePage({
  params
}: {
  params: Promise<{ releaseId: string }>;
}) {
  const { releaseId } = await params;

  return (
    <main style={{ display: 'grid', gap: '1rem', padding: '1rem' }}>
      <header>
        <h1 style={{ margin: 0 }}>Protected Credential Release</h1>
        <p style={{ margin: '0.25rem 0 0', color: 'var(--text-muted)' }}>
          Verify your assigned account details and redeem your one-time authorized credential.
        </p>
      </header>
      <CredentialRevealPanel releaseId={releaseId} />
    </main>
  );
}
