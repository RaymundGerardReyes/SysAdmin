'use client';

import Link from 'next/link';
import { usePathname } from 'next/navigation';
import { motion } from 'motion/react';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { hasAnyRole, hasPermission } from '@/lib/auth/permission-guard';
import { EQ_SPRING_INDICATOR } from '@/components/motion/motion-presets';
import { cn } from '@/lib/utils/cn';

export interface NavItem {
  readonly href: string;
  readonly label: string;
  readonly section: 'Workspace' | 'Organization' | 'Access & Billing' | 'Governance & Platform';
  readonly requiredPermission?: string;
  readonly allowedRoles: ReadonlyArray<string>;
}

const SECTION_ORDER: ReadonlyArray<NavItem['section']> = [
  'Workspace',
  'Organization',
  'Access & Billing',
  'Governance & Platform'
];

const WORKSPACE_NAV_ITEMS: ReadonlyArray<NavItem> = [
  { section: 'Workspace', href: '/overview', label: 'Overview', requiredPermission: 'Reporting.GetWorkspaceOverview', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Finance', 'Auditor', 'Staff'] },
  { section: 'Workspace', href: '/notifications', label: 'Notifications', requiredPermission: 'Notifications.ListUserNotifications', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Finance', 'Auditor', 'Staff'] },
  { section: 'Workspace', href: '/reporting', label: 'Ranked Search & Export', requiredPermission: 'Reporting.ExecuteAuthorizedRankedSearch', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Finance', 'Auditor'] },
  { section: 'Organization', href: '/core/departments', label: 'Departments', requiredPermission: 'Core.ListDepartments', allowedRoles: ['Admin', 'HRAdmin', 'Auditor'] },
  { section: 'Organization', href: '/core/employees', label: 'Employees (360)', requiredPermission: 'Core.ListEmployees', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Auditor'] },
  { section: 'Organization', href: '/core/org-chart', label: 'Org Chart', requiredPermission: 'Core.ListEmployees', allowedRoles: ['Admin', 'HRAdmin', 'ITOps', 'Auditor'] },
  { section: 'Access & Billing', href: '/access/services', label: 'Services & Accounts', requiredPermission: 'Access.ListServices', allowedRoles: ['Admin', 'ITOps', 'Auditor'] },
  { section: 'Access & Billing', href: '/access/assignments', label: 'Access Matrix', requiredPermission: 'Access.GetEmployeesByService', allowedRoles: ['Admin', 'ITOps', 'HRAdmin', 'Auditor'] },
  { section: 'Access & Billing', href: '/billing/subscriptions', label: 'Subscriptions & Ledger', requiredPermission: 'Billing.GetSubscriptionDueSummary', allowedRoles: ['Admin', 'Finance', 'Auditor'] },
  { section: 'Governance & Platform', href: '/governance/audit', label: 'Audit & Safe Restore', requiredPermission: 'Governance.SearchAuditEvents', allowedRoles: ['Admin', 'GovernanceAdmin', 'Auditor'] },
  { section: 'Governance & Platform', href: '/governance/section-visibility', label: 'Section Visibility', requiredPermission: 'Governance.ListHiddenSections', allowedRoles: ['Admin', 'GovernanceAdmin'] },
  { section: 'Governance & Platform', href: '/governance/outbox', label: 'Outbox Dead Letters', requiredPermission: 'Governance.ListDeadLetterOutbox', allowedRoles: ['Admin', 'GovernanceAdmin'] },
  { section: 'Governance & Platform', href: '/identity/users', label: 'Identity & Sessions', requiredPermission: 'Identity.ListApplicationUsers', allowedRoles: ['Admin', 'SecurityAdmin'] },
  { section: 'Governance & Platform', href: '/identity/roles', label: 'Roles & Policies', requiredPermission: 'Identity.ListRoles', allowedRoles: ['Admin', 'SecurityAdmin'] },
  { section: 'Governance & Platform', href: '/migration', label: 'Migration Control Plane', requiredPermission: 'Migration.ListContractStatuses', allowedRoles: ['Admin', 'GovernanceAdmin'] }
];

export interface RoleAwareNavProps {
  readonly session: AuthenticatedSessionContext | null;
  readonly onNavigate?: () => void;
  readonly layoutIdPrefix?: string;
}

export function RoleAwareNav({
  session,
  onNavigate,
  layoutIdPrefix = 'sidebar'
}: RoleAwareNavProps) {
  const pathname = usePathname() ?? '';
  const visibleItems = WORKSPACE_NAV_ITEMS.filter(
    (item) =>
      (item.requiredPermission ? hasPermission(session, item.requiredPermission) : false) ||
      hasAnyRole(session, item.allowedRoles)
  );

  const grouped = SECTION_ORDER.map((section) => ({
    section,
    items: visibleItems.filter((item) => item.section === section)
  })).filter((group) => group.items.length > 0);

  return (
    <nav aria-label="Primary workspace navigation" className="flex flex-col gap-5">
      {grouped.map((group) => (
        <div key={group.section} className="flex flex-col gap-1">
          <div className="px-2.5 text-[0.6875rem] font-semibold tracking-wider text-text-muted uppercase">
            {group.section}
          </div>
          <ul className="m-0 flex list-none flex-col gap-0.5 p-0">
            {group.items.map((item) => {
              const active = pathname === item.href || pathname.startsWith(`${item.href}/`);
              return (
                <li key={item.href} className="relative">
                  <Link
                    href={item.href}
                    aria-current={active ? 'page' : undefined}
                    onClick={onNavigate}
                    className={cn(
                      'relative flex min-h-10 items-center rounded-lg px-2.5 py-2 text-sm no-underline transition-colors duration-150',
                      active
                        ? 'font-semibold text-white'
                        : 'font-medium text-text-primary hover:bg-surface-muted'
                    )}
                  >
                    {active ? (
                      <motion.span
                        layoutId={`${layoutIdPrefix}-nav-active-pill`}
                        transition={EQ_SPRING_INDICATOR}
                        aria-hidden="true"
                        className="absolute inset-0 rounded-lg bg-brand-accent shadow-xs"
                      />
                    ) : null}
                    <span className="relative z-10 truncate">{item.label}</span>
                  </Link>
                </li>
              );
            })}
          </ul>
        </div>
      ))}
    </nav>
  );
}
