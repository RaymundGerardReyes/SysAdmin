import Link from 'next/link';
import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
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
      <PageHeading tag="Administration" title="EduQuest users"
        description="People who can sign in to EduQuest, what they can do, and when they signed in. Employee records are kept separately.">
        <div className="mt-3 flex flex-wrap gap-4 text-sm font-semibold text-brand-accent">
          <Link href="/identity/roles">Roles &amp; permissions</Link>
          <Link href="/identity/users/sync-health">Sign-in list sync</Link>
        </div>
      </PageHeading>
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
