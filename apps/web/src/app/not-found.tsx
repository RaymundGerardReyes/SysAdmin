import Link from 'next/link';

export default function NotFoundPage() {
  return (
    <main style={{ padding: '3rem 1.5rem', maxInlineSize: '40rem', margin: '0 auto' }}>
      <h1 id="page-heading" tabIndex={-1}>
        404 — Operational Resource Not Found
      </h1>
      <p style={{ color: 'var(--text-muted)' }}>
        The requested EduQuest administrative route does not exist or has moved.
      </p>
      <Link href="/overview" className="eq-btn eq-btn-primary">
        Return to Workspace Overview
      </Link>
    </main>
  );
}
