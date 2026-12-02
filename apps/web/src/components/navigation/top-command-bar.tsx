import Link from 'next/link';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { Badge } from '@/components/ui/badge';
import { SignOutButton } from '@/features/identity/auth/components/sign-out-button';
import { GlobalCommandSearch } from '@/features/reporting/search/components/global-command-search';
import { NotificationCenterPopover } from '@/features/notifications/alerts/components/notification-center-popover';

export interface TopCommandBarProps {
  readonly session: AuthenticatedSessionContext | null;
}

export function TopCommandBar({ session }: TopCommandBarProps) {
  return (
    <header
      style={{
        display: 'flex',
        justifyContent: 'space-between',
        alignItems: 'center',
        gap: '1rem',
        padding: '0.875rem 1.5rem',
        borderBlockEnd: '1px solid var(--border-subtle)',
        background: 'var(--surface-card)',
        flexWrap: 'wrap'
      }}
    >
      <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
        <GlobalCommandSearch />
        <NotificationCenterPopover />
      </div>
      <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem' }}>
        {session ? (
          <>
            <span style={{ fontSize: '0.875rem', fontWeight: 600 }}>{session.displayName}</span>
            <Badge tone="accent">{session.roles.join(', ')}</Badge>
            <SignOutButton />
          </>
        ) : (
          <Link href="/login" className="eq-btn eq-btn-primary" style={{ textDecoration: 'none' }}>
            Sign In
          </Link>
        )}
      </div>
    </header>
  );
}
