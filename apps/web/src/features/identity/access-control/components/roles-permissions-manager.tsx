'use client';

import { useState } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import {
  listRoles,
  type PermissionSummaryDto,
  type RoleSummaryDto
} from '../api/access-control.client';
import { CreateRoleModal } from './create-role-modal';
import { RolePermissionsModal } from './role-permissions-modal';

export interface RolesPermissionsManagerProps {
  readonly initialRoles: ReadonlyArray<RoleSummaryDto>;
  readonly permissions: ReadonlyArray<PermissionSummaryDto>;
}

export function RolesPermissionsManager({
  initialRoles,
  permissions
}: RolesPermissionsManagerProps) {
  const [roles, setRoles] = useState<ReadonlyArray<RoleSummaryDto>>(initialRoles);
  const [createOpen, setCreateOpen] = useState(false);
  const [editingRole, setEditingRole] = useState<RoleSummaryDto | null>(null);
  const [statusMessage, setStatusMessage] = useState<string | null>(null);

  const reloadRoles = async () => {
    const latest = await listRoles();
    setRoles(latest);
    if (editingRole) {
      setEditingRole(latest.find((r) => r.id === editingRole.id) ?? null);
    }
  };

  return (
    <section aria-labelledby="roles-matrix-heading" style={{ marginBlockEnd: '2rem' }}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBlockEnd: '0.75rem' }}>
        <h2 id="roles-matrix-heading" style={{ margin: 0 }}>
          RBAC Roles & Permission Matrix
        </h2>
        <Button type="button" variant="primary" onClick={() => setCreateOpen(true)}>
          Create Role
        </Button>
      </div>

      {statusMessage ? (
        <div role="status" style={{ marginBlockEnd: '0.75rem', fontSize: '0.875rem' }}>
          {statusMessage}
        </div>
      ) : null}

      <DataTable
        caption="Workspace RBAC Roles"
        rows={roles}
        getRowKey={(r) => r.id}
        columns={[
          { key: 'code', header: 'Code', isRowHeader: true, render: (r) => <code>{r.code}</code> },
          { key: 'name', header: 'Role Name', render: (r) => r.name },
          { key: 'description', header: 'Description', render: (r) => r.description || '—' },
          {
            key: 'permissions',
            header: 'Assigned Permissions',
            render: (r) => (
              <Badge variant="accent">{`${(r.permissionCodes ?? []).length} permission(s)`}</Badge>
            )
          },
          {
            key: 'actions',
            header: 'Actions',
            render: (r) => (
              <Button
                type="button"
                aria-label={`Edit permissions for ${r.code}`}
                onClick={() => setEditingRole(r)}
              >
                Edit Permissions
              </Button>
            )
          }
        ]}
      />

      <CreateRoleModal
        open={createOpen}
        onClose={() => setCreateOpen(false)}
        onCreated={async (code) => {
          await reloadRoles();
          setStatusMessage(`Created role ${code}.`);
        }}
      />

      <RolePermissionsModal
        role={editingRole}
        permissions={permissions}
        onClose={() => setEditingRole(null)}
        onSaved={async (code) => {
          await reloadRoles();
          setStatusMessage(`Updated permissions for role ${code}.`);
        }}
        onReloadLatest={reloadRoles}
      />
    </section>
  );
}
