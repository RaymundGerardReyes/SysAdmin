import { describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen } from '@testing-library/react';
import { Spinner } from '@/components/ui/spinner';
import { KpiGridSkeleton, TableSkeleton } from '@/components/ui/skeleton';
import { MobileNavDrawer } from '@/components/navigation/mobile-nav-drawer';
import { RoleAwareNav } from '@/components/navigation/role-aware-nav';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';

vi.mock('next/navigation', () => ({
  usePathname: () => '/overview'
}));

const staffSession: AuthenticatedSessionContext = {
  isAuthenticated: true,
  actorId: '0193a8f2-0000-7000-8000-000000000002',
  sessionId: '0193a8f2-0000-7000-8000-000000000001',
  email: 'staff@eduquest.test',
  displayName: 'Staff User',
  roles: ['STAFF'],
  permissions: ['Reporting.GetWorkspaceOverview', 'Notifications.ListUserNotifications']
};

describe('UI/UX Modernization Primitives (Tailwind v4 + Motion + modern-web-guidance)', () => {
  it('renders semantic indeterminate <progress> spinner and content-matched skeletons', () => {
    render(
      <div>
        <Spinner label="Loading workspace" size="md" />
        <KpiGridSkeleton count={3} />
        <TableSkeleton rows={2} columns={3} />
      </div>
    );

    const progress = screen.getByRole('progressbar', { name: 'Loading workspace' });
    expect(progress.tagName).toBe('PROGRESS');
    expect(progress).not.toHaveAttribute('value');
    expect(screen.getByRole('status', { name: 'Loading metrics' })).toBeInTheDocument();
    expect(screen.getByRole('status', { name: 'Loading table data' })).toBeInTheDocument();
  });

  it('preserves RBAC filtering and marks active page in grouped RoleAwareNav', () => {
    render(<RoleAwareNav session={staffSession} />);

    const overviewLink = screen.getByRole('link', { name: 'Overview' });
    expect(overviewLink).toHaveAttribute('aria-current', 'page');
    expect(screen.getByRole('link', { name: 'Notifications' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Roles & permissions' })).not.toBeInTheDocument();
  });

  it('opens and closes MobileNavDrawer via native dialog showModal and close', () => {
    const showModal = vi.fn(function (this: HTMLDialogElement) {
      this.setAttribute('open', '');
    });
    const close = vi.fn(function (this: HTMLDialogElement) {
      this.removeAttribute('open');
      this.dispatchEvent(new Event('close'));
    });
    HTMLDialogElement.prototype.showModal = showModal;
    HTMLDialogElement.prototype.close = close;

    render(<MobileNavDrawer session={staffSession} />);

    const trigger = screen.getByRole('button', { name: 'Open navigation menu' });
    expect(trigger).toHaveAttribute('aria-expanded', 'false');

    fireEvent.click(trigger);
    expect(showModal).toHaveBeenCalledTimes(1);
    expect(trigger).toHaveAttribute('aria-expanded', 'true');

    fireEvent.click(screen.getByRole('button', { name: 'Close navigation menu' }));
    expect(close).toHaveBeenCalledTimes(1);
    expect(trigger).toHaveAttribute('aria-expanded', 'false');
  });
});
