import Link from 'next/link';

export function NotificationTabs({
  current,
  showRules
}: {
  readonly current: 'Inbox' | 'Rules';
  readonly showRules: boolean;
}) {
  return (
    <nav aria-label="Notification views" className="flex gap-2">
      <Link className={current === 'Inbox' ? 'eq-btn eq-btn-primary' : 'eq-btn'}
        href="/notifications" aria-current={current === 'Inbox' ? 'page' : undefined}>Inbox</Link>
      {showRules ? (
        <Link className={current === 'Rules' ? 'eq-btn eq-btn-primary' : 'eq-btn'}
          href="/notifications/rules" aria-current={current === 'Rules' ? 'page' : undefined}>Rules</Link>
      ) : null}
    </nav>
  );
}
