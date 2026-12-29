import type { StaticImageData } from 'next/image';
import AppWindow from '@/assets/workspace/AppWindow.svg';
import Bell from '@/assets/workspace/Bell.svg';
import Building2 from '@/assets/workspace/Building2.svg';
import CreditCard from '@/assets/workspace/CreditCard.svg';
import LayoutDashboard from '@/assets/workspace/LayoutDashboard.svg';
import Users from '@/assets/workspace/Users.svg';

export interface NavItem {
  readonly href: string;
  readonly label: string;
  readonly permission: string;
  readonly icon?: StaticImageData;
}

export interface NavGroup {
  readonly title: string;
  /** Occasional tools stay folded until one of them is open. */
  readonly collapsible?: boolean;
  readonly items: ReadonlyArray<NavItem>;
}

/** Grouped by what someone wants to do. Each label matches the title of the page it opens. */
export const NAV_GROUPS: ReadonlyArray<NavGroup> = [
  { title: 'Home', items: [
    { href: '/overview', label: 'Overview', permission: 'Reporting.GetWorkspaceOverview', icon: LayoutDashboard },
    { href: '/notifications', label: 'Notifications', permission: 'Notifications.ListUserNotifications', icon: Bell }
  ] },
  { title: 'Services', items: [
    { href: '/access/services', label: 'Services & logins', permission: 'Access.ListServices', icon: AppWindow },
    { href: '/billing/subscriptions', label: 'Subscriptions', permission: 'Billing.GetSubscriptionDueSummary', icon: CreditCard },
    { href: '/access/assignments', label: 'Who has access', permission: 'Access.GetEmployeesByService', icon: Users }
  ] },
  { title: 'People', items: [
    { href: '/core/employees', label: 'Employees', permission: 'Core.ListEmployees', icon: Users },
    { href: '/core/departments', label: 'Departments', permission: 'Core.ListDepartments', icon: Building2 },
    { href: '/core/org-chart', label: 'Organization chart', permission: 'Core.ListEmployees', icon: Building2 }
  ] },
  { title: 'Reports', collapsible: true, items: [
    { href: '/reporting', label: 'Search & export', permission: 'Reporting.ExecuteAuthorizedRankedSearch' },
    { href: '/reporting/crm-intelligence', label: 'CRM reports', permission: 'Reporting.AnalyzeCrmItineraries' }
  ] },
  { title: 'Administration', collapsible: true, items: [
    { href: '/identity/users', label: 'EduQuest users', permission: 'Identity.ListApplicationUsers' },
    { href: '/identity/roles', label: 'Roles & permissions', permission: 'Identity.ListRoles' },
    { href: '/governance/audit', label: 'Change history', permission: 'Governance.SearchAuditEvents' },
    { href: '/governance/section-visibility', label: 'Hidden sections', permission: 'Governance.ListHiddenSections' },
    { href: '/governance/outbox', label: 'Failed background tasks', permission: 'Governance.ListDeadLetterOutbox' },
    { href: '/migration', label: 'Data migration', permission: 'Migration.ListContractStatuses' }
  ] }
];

/** The most specific match wins, so a nested page never highlights its parent as well. */
export function findActiveNavItem(pathname: string): NavItem | undefined {
  return NAV_GROUPS.flatMap((group) => group.items)
    .filter(({ href }) => pathname === href || pathname.startsWith(href + '/'))
    .sort((a, b) => b.href.length - a.href.length)[0];
}
