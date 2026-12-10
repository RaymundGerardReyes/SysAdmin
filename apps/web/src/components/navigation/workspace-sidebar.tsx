import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { RoleAwareNav } from './role-aware-nav';
import { WorkspaceBrand } from './workspace-brand';

export function WorkspaceSidebar({ session }: { readonly session: AuthenticatedSessionContext | null }) {
  return (
    <aside
      aria-label="Workspace sidebar"
      className="eq-workspace-sidebar sticky top-0 hidden h-dvh flex-col gap-7 overflow-y-auto px-[18px] pt-[30px] pb-6 min-[900px]:flex"
    >
      <WorkspaceBrand />
      <div className="rounded-lg bg-white/13 p-3">
        <p className="text-[11px] text-[#e9d7f0]">WORKSPACE</p>
        <p className="mt-1 text-xs font-semibold text-white">EduQuest · Internal V1</p>
      </div>
      <RoleAwareNav session={session} />
    </aside>
  );
}
