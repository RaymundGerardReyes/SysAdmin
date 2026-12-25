'use client';

import Image, { type StaticImageData } from 'next/image';
import Link from 'next/link';
import { usePathname } from 'next/navigation';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { hasPermission } from '@/lib/auth/permission-guard';
import { cn } from '@/lib/utils/cn';
import LayoutDashboard from '@/assets/workspace/LayoutDashboard.svg';
import Users from '@/assets/workspace/Users.svg';
import Building2 from '@/assets/workspace/Building2.svg';
import AppWindow from '@/assets/workspace/AppWindow.svg';
import CreditCard from '@/assets/workspace/CreditCard.svg';
import ShieldCheck from '@/assets/workspace/ShieldCheck.svg';
import History from '@/assets/workspace/History.svg';
import Bell from '@/assets/workspace/Bell.svg';
import ClipboardCheck from '@/assets/workspace/ClipboardCheck.svg';
import LayoutDashboardInactive from '@/assets/workspace/LayoutDashboardInactive.svg';

interface NavItem {
  readonly href: string;
  readonly label: string;
  readonly permission: string;
  readonly icon?: StaticImageData;
}

const GROUPS: ReadonlyArray<{ title: string; items: ReadonlyArray<NavItem> }> = [
  { title: 'Manage workspace', items: [
    { href: '/overview', label: 'Overview', permission: 'Reporting.GetWorkspaceOverview', icon: LayoutDashboard },
    { href: '/core/employees', label: 'Employees', permission: 'Core.ListEmployees', icon: Users },
    { href: '/core/departments', label: 'Departments', permission: 'Core.ListDepartments', icon: Building2 },
    { href: '/access/services', label: 'Services & access', permission: 'Access.ListServices', icon: AppWindow },
    { href: '/billing/subscriptions', label: 'Subscriptions', permission: 'Billing.GetSubscriptionDueSummary', icon: CreditCard },
    { href: '/identity/users', label: 'Application users', permission: 'Identity.ListApplicationUsers', icon: ShieldCheck },
    { href: '/governance/audit', label: 'Audit & versions', permission: 'Governance.SearchAuditEvents', icon: History },
    { href: '/notifications', label: 'Notifications', permission: 'Notifications.ListUserNotifications', icon: Bell },
    { href: '/migration', label: 'Migration & release', permission: 'Migration.ListContractStatuses', icon: ClipboardCheck },
  ] },
  { title: 'Workspace tools', items: [
    { href: '/reporting', label: 'Ranked Search & Export', permission: 'Reporting.ExecuteAuthorizedRankedSearch' },
    { href: '/reporting/crm-intelligence', label: 'CRM Intelligence', permission: 'Reporting.AnalyzeCrmItineraries' },
    { href: '/core/org-chart', label: 'Org Chart', permission: 'Core.ListEmployees' },
    { href: '/access/assignments', label: 'Access Matrix', permission: 'Access.GetEmployeesByService' },
    { href: '/governance/section-visibility', label: 'Section Visibility', permission: 'Governance.ListHiddenSections' },
    { href: '/governance/outbox', label: 'Outbox Dead Letters', permission: 'Governance.ListDeadLetterOutbox' },
    { href: '/identity/roles', label: 'Roles & Policies', permission: 'Identity.ListRoles' },
  ] }
];

export interface RoleAwareNavProps {
  readonly session: AuthenticatedSessionContext | null;
  readonly onNavigate?: () => void;
}

export function RoleAwareNav({ session, onNavigate }: RoleAwareNavProps) {
  const pathname = usePathname() ?? '';
  return (
    <nav aria-label="Primary workspace navigation" className="flex flex-col gap-5">
      {GROUPS.map(({ title, items }) => {
        const visible = items.filter(({ permission }) => hasPermission(session, permission));
        if (!visible.length) return null;

        return (
          <div key={title}>
            <p className="mb-1.5 text-[10px] tracking-wide text-[#e9d7f0] uppercase">{title}</p>
            <ul className="flex list-none flex-col gap-1.5 p-0">
              {visible.map(({ href, icon, label }) => {
                const active = pathname === href || pathname.startsWith(href + '/');
                const iconSrc = href === '/overview' && !active ? LayoutDashboardInactive : icon;
                return (
                  <li key={href}>
                    <Link
                      href={href}
                      aria-current={active ? 'page' : undefined}
                      onClick={onNavigate}
                      className={cn(
                        'eq-workspace-nav-link flex min-h-11 items-center gap-3 rounded-md px-3 text-xs no-underline',
                        active && 'font-semibold'
                      )}
                    >
                      {iconSrc ? <Image src={iconSrc} width={18} height={18} unoptimized alt="" /> : null}
                      <span>{label}</span>
                    </Link>
                  </li>
                );
              })}
            </ul>
          </div>
        );
      })}
    </nav>
  );
}
