import Link from 'next/link';

export function NotificationTabs({
  current,
  showRules
}: {
  readonly current: 'Inbox' | 'Rules' | 'Delivery';
  readonly showRules: boolean;
}) {
  return (
    <nav aria-label="Notification views" className="flex flex-wrap gap-2 border-b border-border-subtle pb-3">
      <Link className={current === 'Inbox' ? 'eq-btn eq-btn-primary' : 'eq-btn'}
        href="/notifications" aria-current={current === 'Inbox' ? 'page' : undefined}>Inbox</Link>
      {showRules ? (
        <Link className={current === 'Rules' ? 'eq-btn eq-btn-primary' : 'eq-btn'}
          href="/notifications/rules" aria-current={current === 'Rules' ? 'page' : undefined}>Rules</Link>
      ) : null}
      <Link className={current === 'Delivery' ? 'eq-btn eq-btn-primary' : 'eq-btn'}
        href="/notifications/delivery" aria-current={current === 'Delivery' ? 'page' : undefined}>Delivery &amp; channels</Link>
    </nav>
  );
}
