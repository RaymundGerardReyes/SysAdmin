import Link from 'next/link';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { Badge } from '@/components/ui/badge';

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
        flexWrap: 'wrap',
        padding: '0.75rem 1.5rem',
        borderBlockEnd: '1px solid var(--border-subtle)',
        background: 'var(--surface-card)'
      }}
    >
      <div style={{ display: 'flex', alignItems: 'center', gap: '0.75rem' }}>
        <Link href="/reporting" className="eq-btn">
          Global Ranked Search
        </Link>
        <Link href="/notifications" className="eq-btn">
          Notifications Inbox
        </Link>
      </div>

      <div style={{ display: 'flex', alignItems: 'center', gap: '0.5rem' }}>
        {session ? (
          <>
            <span style={{ fontSize: '0.875rem', fontWeight: 600 }}>{session.displayName}</span>
            <Badge tone="info">{session.roles[0] ?? 'Authenticated'}</Badge>
          </>
        ) : (
          <Link href="/login" className="eq-btn">
            Sign In
          </Link>
        )}
      </div>
    </header>
  );
}
