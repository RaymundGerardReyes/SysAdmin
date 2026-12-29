import Link from 'next/link';

export type MigrationView = 'live' | 'plan';

const VIEWS: ReadonlyArray<{ view: MigrationView; label: string; href: string }> = [
  { view: 'live', label: 'Live status & tools', href: '/migration' },
  { view: 'plan', label: 'Rehearsal plan', href: '/migration?view=plan' }
];

export function MigrationTabs({ current }: { readonly current: MigrationView }) {
  return (
    <nav aria-label="Migration views" className="flex flex-wrap gap-2 border-b border-border-subtle pb-3">
      {VIEWS.map(({ view, label, href }) => (
        <Link key={view} href={href} className={view === current ? 'eq-btn eq-btn-primary' : 'eq-btn'}
          aria-current={view === current ? 'page' : undefined}>{label}</Link>
      ))}
    </nav>
  );
}
