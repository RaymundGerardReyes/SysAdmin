import Link from 'next/link';
import { WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ApplicationUserTable } from '@/features/identity/users/components/application-user-table';
import { UserSessionsAndRolesDrawer } from '@/features/identity/users/components/user-sessions-and-roles-drawer';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function IdentityUsersPage({
  searchParams
}: {
  readonly searchParams: Promise<{ userId?: string | string[] }>;
}) {
  const { userId } = await searchParams;
  const selected = typeof userId === 'string' && userId ? userId : null;
  const list = await serverApiFetch<ApiSchema<'CursorPageOfApplicationUserSummaryDto'>>('/api/v1/identity/users');

  return (
    <div>
      <header>
        <h1 id="main-heading" tabIndex={-1}>Application users</h1>
        <p className="mt-2 text-sm text-text-muted">Manage application identity, role assignments, and active sessions.</p>
        <div className="mt-3 flex flex-wrap gap-4 text-sm font-semibold text-brand-accent">
          <Link href="/identity/roles">Roles &amp; Policies</Link>
          <Link href="/identity/users/sync-health">Login Registry Sync Health</Link>
        </div>
      </header>
      <WorkspaceDataError error={list.error} />
      <div className={selected ? 'eq-detail-split' : undefined}>
        {list.data ? <ApplicationUserTable initialUsers={list.data.items} /> : <div />}
        {selected ? (
          <section id="selected-record" aria-label="Selected record" className="eq-panel flex flex-col gap-3">
            <Link className="text-sm font-semibold text-brand-accent" href="/identity/users">Close details</Link>
            <UserSessionsAndRolesDrawer key={selected} userId={selected} />
          </section>
        ) : null}
      </div>
    </div>
  );
}
