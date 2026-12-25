import Link from 'next/link';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { hasPermission } from '@/lib/auth/permission-guard';
import { Badge } from '@/components/ui/badge';
import { MobileNavDrawer } from '@/components/navigation/mobile-nav-drawer';
import { SignOutButton } from '@/features/identity/auth/components/sign-out-button';
import { GlobalCommandSearch } from '@/features/reporting/search/components/global-command-search';
import { NotificationCenterPopover } from '@/features/notifications/alerts/components/notification-center-popover';

export interface TopCommandBarProps {
  readonly session: AuthenticatedSessionContext | null;
}

function getUserInitials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return 'EQ';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
}

export function TopCommandBar({ session }: TopCommandBarProps) {
  return (
    <header className="sticky top-0 z-30 flex min-h-[76px] flex-wrap items-center justify-between gap-3 border-b border-border-subtle bg-surface-card px-4 py-2.5 sm:px-8">
      <div className="flex flex-wrap items-center gap-2.5">
        <MobileNavDrawer session={session} />
        <GlobalCommandSearch />
      </div>
      <div className="flex flex-wrap items-center gap-2.5">
        {hasPermission(session, 'Notifications.ListUserNotifications') ? <NotificationCenterPopover compact /> : null}
        {session ? (
          <>
            <div className="hidden items-center gap-2 sm:flex">
              <span
                aria-hidden="true"
                className="grid h-8 w-8 shrink-0 place-items-center rounded-full border border-border-subtle bg-surface-muted text-xs font-semibold text-text-primary"
              >
                {getUserInitials(session.displayName)}
              </span>
              <span className="max-w-44 truncate text-sm font-medium text-text-primary">
                {session.displayName}
              </span>
            </div>
            <Badge tone="accent">{session.roles.join(', ')}</Badge>
            <SignOutButton />
          </>
        ) : (
          <Link href="/login" className="eq-btn eq-btn-primary no-underline">
            Sign In
          </Link>
        )}
      </div>
    </header>
  );
}
