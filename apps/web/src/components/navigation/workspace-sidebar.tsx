import Image from 'next/image';
import shield from '@/assets/workspace/Shield.svg';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';
import { RoleAwareNav } from './role-aware-nav';
import { WorkspaceBrand } from './workspace-brand';

export function WorkspaceSidebar({ session }: { readonly session: AuthenticatedSessionContext | null }) {
  return (
    <aside
      aria-label="Workspace sidebar"
      className="eq-workspace-sidebar sticky top-0 hidden h-dvh flex-col gap-5 overflow-y-auto px-4 py-6 lg:flex"
    >
      <WorkspaceBrand />
      <WorkspaceIdentity />
      <RoleAwareNav session={session} />
    </aside>
  );
}

export function WorkspaceIdentity() {
  return (
    <div className="flex items-center gap-3 rounded-[10px] border border-white/15 bg-white/7 px-3.5 py-3">
      <Image src={shield} width={20} height={20} unoptimized alt="" />
      <div><strong className="text-white">Internal V1</strong><p className="text-xs">EduQuest workspace</p></div>
    </div>
  );
}
