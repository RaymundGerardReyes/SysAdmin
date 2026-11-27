export default function OverviewPage() {
  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        EduQuest Operations Overview
      </h1>
      <p style={{ color: 'var(--text-muted)' }}>
        Select a domain module from the primary sidebar to manage master records, entitlements, and governance.
      </p>
    </div>
  );
}
