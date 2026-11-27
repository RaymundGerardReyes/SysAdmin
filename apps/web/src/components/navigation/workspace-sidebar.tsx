import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { RoleAwareNav } from './role-aware-nav';

export interface WorkspaceSidebarProps {
  readonly session: AuthenticatedSessionContext | null;
}

export function WorkspaceSidebar({ session }: WorkspaceSidebarProps) {
  return (
    <aside
      aria-label="Workspace sidebar"
      style={{
        padding: '1.25rem 1rem',
        borderInlineEnd: '1px solid var(--border-subtle)',
        background: 'var(--surface-card)'
      }}
    >
      <div style={{ marginBlockEnd: '1.25rem' }}>
        <strong style={{ fontSize: '1.125rem', display: 'block' }}>EduQuest Admin</strong>
        <span style={{ fontSize: '0.75rem', color: 'var(--text-muted)' }}>
          Zero-Trust Internal Control Plane
        </span>
      </div>
      <RoleAwareNav session={session} />
    </aside>
  );
}
