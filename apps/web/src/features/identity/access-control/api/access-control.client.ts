import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type RoleSummaryDto = ApiSchema<'RoleSummaryDto'>;
export type RoleCreatedDto = ApiSchema<'RoleCreatedDto'>;
export type RolePermissionsUpdatedDto = ApiSchema<'RolePermissionsUpdatedDto'>;
export type PermissionSummaryDto = ApiSchema<'PermissionSummaryDto'>;
export type UserRoleChangedDto = ApiSchema<'UserRoleChangedDto'>;
export type ResourcePolicyDto = ApiSchema<'ResourcePolicyDto'>;
export type CursorPageOfResourcePolicyDto = ApiSchema<'CursorPageOfResourcePolicyDto'>;
export type CreateRoleRequest = ApiSchema<'CreateRoleRequest'>;
export type SetRolePermissionsRequest = ApiSchema<'SetRolePermissionsRequest'>;
export type CreateResourcePolicyRequest = ApiSchema<'CreateResourcePolicyRequest'>;
export type PolicyEffect = ApiSchema<'PolicyEffect'>;

export interface ListResourcePoliciesParams {
  readonly userId?: string;
  readonly resourceType?: string;
  readonly cursor?: string;
  readonly pageSize?: number;
}

export function listRoles() {
  return browserApiFetch<ReadonlyArray<RoleSummaryDto>>('/api/v1/identity/roles');
}

export function createRole(payload: CreateRoleRequest) {
  return browserApiFetch<RoleCreatedDto>('/api/v1/identity/roles', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'role-create'
  });
}

export function listPermissions(module?: string) {
  const suffix = module ? `?module=${encodeURIComponent(module)}` : '';
  return browserApiFetch<ReadonlyArray<PermissionSummaryDto>>(
    `/api/v1/identity/permissions${suffix}`
  );
}

export function setRolePermissions(roleId: string, payload: SetRolePermissionsRequest) {
  return browserApiFetch<RolePermissionsUpdatedDto>(
    `/api/v1/identity/roles/${encodeURIComponent(roleId)}/permissions`,
    {
      method: 'PUT',
      body: payload,
      idempotencyPrefix: 'role-perms'
    }
  );
}

export function assignUserRole(userId: string, roleId: string) {
  return browserApiFetch<UserRoleChangedDto>(
    `/api/v1/identity/users/${encodeURIComponent(userId)}/roles/${encodeURIComponent(roleId)}`,
    {
      method: 'POST',
      idempotencyPrefix: 'usr-role-assign'
    }
  );
}

export function revokeUserRole(userId: string, roleId: string, auditReason: string) {
  return browserApiFetch<UserRoleChangedDto>(
    `/api/v1/identity/users/${encodeURIComponent(userId)}/roles/${encodeURIComponent(roleId)}?auditReason=${encodeURIComponent(auditReason)}`,
    {
      method: 'DELETE',
      idempotencyPrefix: 'usr-role-revoke'
    }
  );
}

export function listResourcePolicies(params: ListResourcePoliciesParams = {}) {
  const qs = new URLSearchParams();
  if (params.userId) qs.set('userId', params.userId);
  if (params.resourceType) qs.set('resourceType', params.resourceType);
  if (params.cursor) qs.set('cursor', params.cursor);
  if (params.pageSize) qs.set('pageSize', String(params.pageSize));
  const suffix = qs.toString() ? `?${qs.toString()}` : '';
  return browserApiFetch<CursorPageOfResourcePolicyDto>(
    `/api/v1/identity/resource-policies${suffix}`
  );
}

export function createResourcePolicy(payload: CreateResourcePolicyRequest) {
  return browserApiFetch<ResourcePolicyDto>('/api/v1/identity/resource-policies', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'policy-create'
  });
}

export function deleteResourcePolicy(policyId: string, auditReason: string) {
  return browserApiFetch<void>(
    `/api/v1/identity/resource-policies/${encodeURIComponent(policyId)}?auditReason=${encodeURIComponent(auditReason)}`,
    {
      method: 'DELETE',
      idempotencyPrefix: 'policy-delete'
    }
  );
}
