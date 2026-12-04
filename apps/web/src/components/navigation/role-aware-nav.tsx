'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { hasAnyRole } from '@/lib/auth/permission-guard';

export interface NavItem {
  readonly href: string;
  readonly label: string;
  readonly allowedRoles: ReadonlyArray<string>;
}

const WORKSPACE_NAV_ITEMS: ReadonlyArray<NavItem> = [
  { href: '/overview', label: 'Overview', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Finance', 'Auditor', 'Staff'] },
  { href: '/core/departments', label: 'Departments', allowedRoles: ['Admin', 'HRAdmin', 'Auditor'] },
  { href: '/core/employees', label: 'Employees (360)', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Auditor'] },
  { href: '/access/services', label: 'Services & Accounts', allowedRoles: ['Admin', 'ITOps', 'Auditor'] },
  { href: '/access/assignments', label: 'Access Matrix', allowedRoles: ['Admin', 'ITOps', 'HRAdmin', 'Auditor'] },
  { href: '/billing/subscriptions', label: 'Subscriptions & Ledger', allowedRoles: ['Admin', 'Finance', 'Auditor'] },
  { href: '/notifications', label: 'Notifications', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Finance', 'Auditor', 'Staff'] },
  { href: '/reporting', label: 'Ranked Search & Export', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Finance', 'Auditor'] },
  { href: '/governance/audit', label: 'Audit & Safe Restore', allowedRoles: ['Admin', 'GovernanceAdmin', 'Auditor'] },
  { href: '/governance/section-visibility', label: 'Section Visibility', allowedRoles: ['Admin', 'GovernanceAdmin'] },
  { href: '/governance/outbox', label: 'Outbox Dead Letters', allowedRoles: ['Admin', 'GovernanceAdmin'] },
  { href: '/identity/users', label: 'Identity & Sessions', allowedRoles: ['Admin', 'SecurityAdmin'] },
  { href: '/identity/roles', label: 'Roles & Policies', allowedRoles: ['Admin', 'SecurityAdmin'] },
  { href: '/migration', label: 'Migration Control Plane', allowedRoles: ['Admin', 'GovernanceAdmin'] }
];

export interface RoleAwareNavProps {
  readonly session: AuthenticatedSessionContext | null;
}

export function RoleAwareNav({ session }: RoleAwareNavProps) {
  const pathname = usePathname() ?? '';
  const visibleItems = WORKSPACE_NAV_ITEMS.filter((item) => hasAnyRole(session, item.allowedRoles));

  return (
    <nav aria-label="Primary workspace navigation">
      <ul style={{ listStyle: 'none', margin: 0, padding: 0, display: 'flex', flexDirection: 'column', gap: '0.25rem' }}>
        {visibleItems.map((item) => {
          const active = pathname === item.href || pathname.startsWith(`${item.href}/`);
          return (
            <li key={item.href}>
              <Link
                href={item.href}
                aria-current={active ? 'page' : undefined}
                style={{
                  display: 'block',
                  padding: '0.625rem 0.75rem',
                  borderRadius: '0.5rem',
                  textDecoration: 'none',
                  fontWeight: active ? 700 : 500,
                  color: active ? '#ffffff' : 'var(--text-primary)',
                  background: active ? 'var(--brand-accent)' : 'transparent'
                }}
              >
                {item.label}
              </Link>
            </li>
          );
        })}
      </ul>
    </nav>
  );
}
