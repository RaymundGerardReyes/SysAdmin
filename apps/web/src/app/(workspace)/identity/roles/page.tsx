import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { RolesPermissionsManager } from '@/features/identity/access-control/components/roles-permissions-manager';
import { ResourcePolicyTable } from '@/features/identity/access-control/components/resource-policy-table';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function IdentityRolesPage() {
  const [rolesRes, permsRes, policiesRes, usersRes] = await Promise.all([
    serverApiFetch<ReadonlyArray<ApiSchema<'RoleSummaryDto'>>>('/api/v1/identity/roles'),
    serverApiFetch<ReadonlyArray<ApiSchema<'PermissionSummaryDto'>>>('/api/v1/identity/permissions'),
    serverApiFetch<ApiSchema<'CursorPageOfResourcePolicyDto'>>('/api/v1/identity/resource-policies'),
    serverApiFetch<ApiSchema<'CursorPageOfApplicationUserSummaryDto'>>('/api/v1/identity/users')
  ]);

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBlockEnd: '1.25rem' }}>
        <div>
          <h1 id="main-heading" tabIndex={-1} style={{ margin: 0 }}>
            Roles &amp; permissions
          </h1>
          <p style={{ margin: '0.25rem 0 0', color: 'var(--text-muted)' }}>
            Choose what each role can do, and add exceptions for one person where needed.
          </p>
        </div>
        <Link href="/identity/users" className="eq-btn" style={{ textDecoration: 'none' }}>
          Back to EduQuest users
        </Link>
      </div>

      <RolesPermissionsManager
        initialRoles={rolesRes.data ?? []}
        permissions={permsRes.data ?? []}
      />

      <ResourcePolicyTable
        initialPolicies={policiesRes.data?.items ?? []}
        users={usersRes.data?.items ?? []}
      />
    </div>
  );
}
