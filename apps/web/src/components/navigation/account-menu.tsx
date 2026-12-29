'use client';

import Link from 'next/link';
import { useRef } from 'react';
import { Badge } from '@/components/ui/badge';
import { Icon, type IconName } from '@/components/ui/icon';
import { SignOutButton } from '@/features/identity/auth/components/sign-out-button';
import { hasPermission } from '@/lib/auth/permission-guard';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';

const SHORTCUTS: ReadonlyArray<{ href: string; label: string; permission: string; icon: IconName }> = [
  { href: '/notifications', label: 'Notifications', permission: 'Notifications.ListUserNotifications', icon: 'bell' },
  { href: '/identity/users', label: 'EduQuest users', permission: 'Identity.ListApplicationUsers', icon: 'user' },
  { href: '/identity/roles', label: 'Roles & permissions', permission: 'Identity.ListRoles', icon: 'lock' }
];

export function getUserInitials(name: string): string {
  const parts = name.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) return 'EQ';
  if (parts.length === 1) return parts[0].slice(0, 2).toUpperCase();
  return `${parts[0][0]}${parts[1][0]}`.toUpperCase();
}

/** Role codes are stored in uppercase: `SYSTEM_ADMIN` reads as `System admin`. */
export function formatRole(code: string): string {
  if (!/^[A-Z0-9_]+$/.test(code) || code.length <= 3) return code;
  const words = code.replaceAll('_', ' ').toLowerCase();
  return words.charAt(0).toUpperCase() + words.slice(1);
}

function Avatar({ name, large = false }: { readonly name: string; readonly large?: boolean }) {
  return (
    <span aria-hidden="true" className={`grid shrink-0 place-items-center rounded-full bg-brand-accent/10 font-semibold text-brand-accent ${large ? 'size-11 text-sm' : 'size-8 text-xs'}`}>
      {getUserInitials(name)}
    </span>
  );
}

export function AccountMenu({ session }: { readonly session: AuthenticatedSessionContext }) {
  const panelRef = useRef<HTMLElement>(null);
  const closePanel = () => panelRef.current?.hidePopover?.();
  const shortcuts = SHORTCUTS.filter(({ permission }) => hasPermission(session, permission));

  return (
    <div>
      <button type="button" className="eq-account-trigger" popoverTarget="workspace-account">
        <span className="sr-only">Account menu</span>
        <Avatar name={session.displayName} />
        <span className="hidden max-w-48 min-w-0 sm:block">
          <strong className="block truncate font-semibold">{session.displayName}</strong>
          <span className="block truncate text-xs text-text-muted">{session.roles.map(formatRole).join(', ')}</span>
        </span>
        <Icon name="chevron" size={15} className="eq-account-chevron" />
      </button>
      <section id="workspace-account" ref={panelRef} popover="auto" aria-label="Account" className="eq-popover eq-account">
        <div className="flex items-center gap-3 p-4">
          <Avatar name={session.displayName} large />
          <div className="min-w-0">
            <p className="font-semibold wrap-anywhere">{session.displayName}</p>
            <p className="text-xs text-text-muted wrap-anywhere">{session.email}</p>
          </div>
        </div>
        {session.roles.length > 0 && (
          <ul aria-label="Your roles" className="flex list-none flex-wrap gap-1.5 px-4 pb-4">
            {session.roles.map((role) => <li key={role}><Badge tone="accent">{formatRole(role)}</Badge></li>)}
          </ul>
        )}
        {shortcuts.length > 0 && (
          <nav aria-label="Account shortcuts" className="border-t border-border-subtle p-2">
            {shortcuts.map(({ href, label, icon }) => (
              <Link key={href} href={href} className="eq-account-link" onClick={closePanel}>
                <Icon name={icon} size={17} className="text-brand-accent" />
                {label}
              </Link>
            ))}
          </nav>
        )}
        <div className="border-t border-border-subtle p-3">
          <SignOutButton className="w-full" />
        </div>
      </section>
    </div>
  );
}
