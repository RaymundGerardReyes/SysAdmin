'use client';

import { Button } from '@/components/ui/button';

export default function RootErrorBoundary({
  error,
  reset
}: {
  readonly error: Error & { digest?: string };
  readonly reset: () => void;
}) {
  return (
    <main style={{ padding: '3rem 1.5rem', maxInlineSize: '40rem', margin: '0 auto' }}>
      <h1 id="page-heading" tabIndex={-1}>
        Workspace View Encountered an Error
      </h1>
      <p style={{ color: 'var(--text-muted)' }}>
        {error.message || 'An unexpected failure interrupted rendering.'}
      </p>
      {error.digest ? (
        <p style={{ fontSize: '0.8125rem', color: 'var(--text-muted)' }}>Digest: {error.digest}</p>
      ) : null}
      <Button variant="primary" onClick={reset}>
        Retry View
      </Button>
    </main>
  );
}
