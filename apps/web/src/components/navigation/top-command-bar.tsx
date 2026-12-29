import Link from 'next/link';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { hasPermission } from '@/lib/auth/permission-guard';
import { CurrentSection } from './role-aware-nav';
import { MobileNavDrawer } from '@/components/navigation/mobile-nav-drawer';
import { AccountMenu } from './account-menu';
import { GlobalCommandSearch } from '@/features/reporting/search/components/global-command-search';
import { NotificationCenterPopover } from '@/features/notifications/alerts/components/notification-center-popover';

export interface TopCommandBarProps {
  readonly session: AuthenticatedSessionContext | null;
}

export function TopCommandBar({ session }: TopCommandBarProps) {
  return (
    <header className="sticky top-0 z-30 flex eq-topbar min-h-[60px] items-center justify-between gap-2 border-b border-border-subtle bg-surface-card px-2.5 sm:min-h-[68px] sm:px-8">
      <div className="flex flex-wrap items-center gap-2.5">
        <MobileNavDrawer session={session} />
        <CurrentSection />
      </div>
      <div className="flex items-center gap-2 sm:gap-4">
        {hasPermission(session, 'Reporting.ExecuteAuthorizedRankedSearch') && <GlobalCommandSearch />}
        {hasPermission(session, 'Notifications.ListUserNotifications') ? <NotificationCenterPopover compact /> : null}
        {session ? (
          <AccountMenu session={session} />
        ) : (
          <Link href="/login" className="eq-btn eq-btn-primary no-underline">
            Sign In
          </Link>
        )}
      </div>
    </header>
  );
}
