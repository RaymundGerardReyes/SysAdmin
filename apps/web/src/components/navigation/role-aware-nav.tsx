'use client';

import Image from 'next/image';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { hasPermission } from '@/lib/auth/permission-guard';
import { cn } from '@/lib/utils/cn';
import LayoutDashboardInactive from '@/assets/workspace/LayoutDashboardInactive.svg';
import { findActiveNavItem, NAV_GROUPS } from './navigation-items';
import { UnreadCount } from './unread-count';
import { WorkspaceHelp } from './workspace-help';

export function CurrentSection() {
  const current = findActiveNavItem(usePathname() ?? '');
  return <span className="hidden truncate text-text-muted sm:block">{current?.label ?? 'Workspace'}</span>;
}

export interface RoleAwareNavProps {
  readonly session: AuthenticatedSessionContext | null;
  readonly onNavigate?: () => void;
}

export function RoleAwareNav({ session, onNavigate }: RoleAwareNavProps) {
  const activeHref = findActiveNavItem(usePathname() ?? '')?.href;
  return (
    <nav aria-label="Primary workspace navigation" className="flex flex-1 flex-col gap-4">
      {NAV_GROUPS.map(({ title, items, collapsible }) => {
        const visible = items.filter(({ permission }) => hasPermission(session, permission));
        if (!visible.length) return null;
        const containsActive = visible.some(({ href }) => href === activeHref);

        const links = (
          <ul className="flex list-none flex-col gap-1 p-0">
            {visible.map(({ href, icon, label }) => {
              const active = href === activeHref;
              const iconSrc = href === '/overview' && !active ? LayoutDashboardInactive : icon;
              return (
                <li key={href}>
                  <Link
                    href={href}
                    aria-current={active ? 'page' : undefined}
                    onClick={onNavigate}
                    className={cn(
                      'eq-workspace-nav-link flex min-h-11 items-center gap-3 rounded-md px-3 text-sm no-underline',
                      active && 'font-semibold'
                    )}
                  >
                    {iconSrc ? <Image src={iconSrc} width={18} height={18} unoptimized alt="" /> : null}
                    <span>{label}</span>
                    {href === '/notifications' && <UnreadCount />}
                  </Link>
                </li>
              );
            })}
          </ul>
        );
        if (collapsible) {
          return (
            <details key={`${title}-${containsActive}`} open={containsActive}>
              <summary className="min-h-11 cursor-pointer content-center px-3 text-sm font-semibold">{title}</summary>
              {links}
            </details>
          );
        }
        return <div key={title}><p className="mb-1.5 px-3 text-xs font-semibold opacity-80">{title}</p>{links}</div>;
      })}
      <WorkspaceHelp />
    </nav>
  );
}
