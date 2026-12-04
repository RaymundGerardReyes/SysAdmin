import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ApplicationUserTable } from '@/features/identity/users/components/application-user-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function IdentityUsersPage() {
  const { data } = await serverApiFetch<ApiSchema<'CursorPageOfApplicationUserSummaryDto'>>(
    '/api/v1/identity/users'
  );

  const initialUsers = data?.items ?? [];

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBlockEnd: '1.25rem' }}>
        <div>
          <h1 id="main-heading" tabIndex={-1} style={{ margin: 0 }}>
            Identity & Session Administration
          </h1>
          <p style={{ margin: '0.25rem 0 0', color: 'var(--text-muted)' }}>
            Manage Google Workspace OIDC bindings, active server-side sessions, and emergency lockouts.
          </p>
        </div>
        <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
          <Link href="/identity/roles" className="eq-btn" style={{ textDecoration: 'none' }}>
            Roles & Policies
          </Link>
          <Link href="/identity/users/sync-health" className="eq-btn" style={{ textDecoration: 'none' }}>
          Login Registry Sync Health
          </Link>
        </div>
      </div>
      <ApplicationUserTable initialUsers={initialUsers} />
    </div>
  );
}
