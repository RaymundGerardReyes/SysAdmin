export default async function MigrationRehearsalDetailPlaceholderPage({
  params
}: {
  readonly params: Promise<{ runId: string }>;
}) {
  const { runId } = await params;
  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Migration Rehearsal Run ({runId})
      </h1>
      <p style={{ color: 'var(--text-muted)' }}>Scheduled for Wave 2 reconciliation scorecard.</p>
    </div>
  );
}
