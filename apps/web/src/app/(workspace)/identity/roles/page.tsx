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
            RBAC Roles &amp; ABAC Resource Policies
          </h1>
          <p style={{ margin: '0.25rem 0 0', color: 'var(--text-muted)' }}>
            Manage workspace role permission matrices and explicit user-scoped Allow/Deny resource policies.
          </p>
        </div>
        <Link href="/identity/users" className="eq-btn" style={{ textDecoration: 'none' }}>
          Back to Identity Users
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
