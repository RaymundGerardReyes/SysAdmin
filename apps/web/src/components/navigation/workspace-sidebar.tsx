import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { RoleAwareNav } from './role-aware-nav';

export interface WorkspaceSidebarProps {
  readonly session: AuthenticatedSessionContext | null;
}

export function WorkspaceSidebar({ session }: WorkspaceSidebarProps) {
  return (
    <aside
      aria-label="Workspace sidebar"
      className="sticky top-0 hidden h-dvh flex-col overflow-y-auto border-e border-border-subtle bg-surface-card px-3.5 py-5 min-[900px]:flex"
    >
      <div className="mb-6 flex items-center gap-2.5 px-2">
        <span
          aria-hidden="true"
          className="grid h-8 w-8 shrink-0 place-items-center rounded-lg bg-brand-accent text-xs font-bold tracking-tight text-white shadow-xs"
        >
          EQ
        </span>
        <div className="min-w-0">
          <strong className="block truncate text-sm font-semibold tracking-tight text-text-primary">
            EduQuest Admin
          </strong>
          <span className="block truncate text-[0.7rem] text-text-muted">
            Zero-Trust Control Plane
          </span>
        </div>
      </div>
      <RoleAwareNav session={session} layoutIdPrefix="desktop-sidebar" />
    </aside>
  );
}
