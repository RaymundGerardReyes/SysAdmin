import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { ApplicationUserTable } from '@/features/identity/users/components/application-user-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function IdentityUsersPage() {
  const { data: session } = await serverApiFetch<ApiSchema<'CurrentSessionDetails'>>(
    '/api/v1/identity/sessions/current'
  );

  const initialUsers = session
    ? [
        {
          id: session.userId,
          businessId: session.userBusinessId,
          email: session.email,
          displayName: session.displayName,
          userStatus: session.userStatus,
          registryDesiredStatus: 'Enabled',
          hasGoogleBound: true,
          activeSessionCount: 1
        }
      ]
    : [];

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
        <Link href="/identity/users/sync-health" className="eq-btn" style={{ textDecoration: 'none' }}>
          Login Registry Sync Health
        </Link>
      </div>
      <ApplicationUserTable initialUsers={initialUsers} />
    </div>
  );
}
