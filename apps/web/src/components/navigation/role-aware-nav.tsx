'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { hasAnyRole, hasPermission } from '@/lib/auth/permission-guard';

export interface NavItem {
  readonly href: string;
  readonly label: string;
  readonly requiredPermission?: string;
  readonly allowedRoles: ReadonlyArray<string>;
}

const WORKSPACE_NAV_ITEMS: ReadonlyArray<NavItem> = [
  { href: '/overview', label: 'Overview', requiredPermission: 'Reporting.GetWorkspaceOverview', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Finance', 'Auditor', 'Staff'] },
  { href: '/core/departments', label: 'Departments', requiredPermission: 'Core.ListDepartments', allowedRoles: ['Admin', 'HRAdmin', 'Auditor'] },
  { href: '/core/employees', label: 'Employees (360)', requiredPermission: 'Core.ListEmployees', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Auditor'] },
  { href: '/core/org-chart', label: 'Org Chart', requiredPermission: 'Core.ListEmployees', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Auditor'] },
  { href: '/access/services', label: 'Services & Accounts', requiredPermission: 'Access.ListServices', allowedRoles: ['Admin', 'ITOps', 'Auditor'] },
  { href: '/access/assignments', label: 'Access Matrix', requiredPermission: 'Access.GetEmployeesByService', allowedRoles: ['Admin', 'ITOps', 'HRAdmin', 'Auditor'] },
  { href: '/billing/subscriptions', label: 'Subscriptions & Ledger', requiredPermission: 'Billing.GetSubscriptionDueSummary', allowedRoles: ['Admin', 'Finance', 'Auditor'] },
  { href: '/notifications', label: 'Notifications', requiredPermission: 'Notifications.ListUserNotifications', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Finance', 'Auditor', 'Staff'] },
  { href: '/reporting', label: 'Ranked Search & Export', requiredPermission: 'Reporting.ExecuteAuthorizedRankedSearch', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Finance', 'Auditor'] },
  { href: '/governance/audit', label: 'Audit & Safe Restore', requiredPermission: 'Governance.SearchAuditEvents', allowedRoles: ['Admin', 'GovernanceAdmin', 'Auditor'] },
  { href: '/governance/section-visibility', label: 'Section Visibility', requiredPermission: 'Governance.ListHiddenSections', allowedRoles: ['Admin', 'GovernanceAdmin'] },
  { href: '/governance/outbox', label: 'Outbox Dead Letters', requiredPermission: 'Governance.ListDeadLetterOutbox', allowedRoles: ['Admin', 'GovernanceAdmin'] },
  { href: '/identity/users', label: 'Identity & Sessions', requiredPermission: 'Identity.ListApplicationUsers', allowedRoles: ['Admin', 'SecurityAdmin'] },
  { href: '/identity/roles', label: 'Roles & Policies', requiredPermission: 'Identity.ListRoles', allowedRoles: ['Admin', 'SecurityAdmin'] },
  { href: '/migration', label: 'Migration Control Plane', requiredPermission: 'Migration.ListContractStatuses', allowedRoles: ['Admin', 'GovernanceAdmin'] }
];

export interface RoleAwareNavProps {
  readonly session: AuthenticatedSessionContext | null;
}

export function RoleAwareNav({ session }: RoleAwareNavProps) {
  const pathname = usePathname() ?? '';
  const visibleItems = WORKSPACE_NAV_ITEMS.filter(
    (item) =>
      (item.requiredPermission ? hasPermission(session, item.requiredPermission) : false) ||
      hasAnyRole(session, item.allowedRoles)
  );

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
