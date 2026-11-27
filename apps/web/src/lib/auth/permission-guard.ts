import type { AuthenticatedSessionContext } from '@/types/rbac.types';

export function hasPermission(
  session: AuthenticatedSessionContext | null | undefined,
  requiredPermission: string
): boolean {
  if (!session || !session.isAuthenticated) return false;
  if (session.permissions.includes('*')) return true;
  return session.permissions.includes(requiredPermission);
}

export function hasAnyRole(
  session: AuthenticatedSessionContext | null | undefined,
  allowedRoles: ReadonlyArray<string>
): boolean {
  if (!session || !session.isAuthenticated) return false;
  if (session.roles.includes('Admin')) return true;
  return allowedRoles.some((r) => session.roles.includes(r));
}
