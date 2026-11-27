import { cookies } from 'next/headers';
import { serverApiFetch } from '@/lib/api/server-fetch';
import type { AuthenticatedSessionContext } from '@/types/rbac.types';

export async function resolveServerSession(): Promise<AuthenticatedSessionContext | null> {
  const cookieStore = await cookies();
  const devBypass =
    process.env.NODE_ENV !== 'production' && process.env.EDUQUEST_DEV_BYPASS_SESSION === 'true';

  if (devBypass) {
    return {
      actorId: 'usr-dev-admin',
      email: 'admin@eduquest.internal',
      displayName: 'Dev System Administrator',
      sessionId: '00000000-0000-0000-0000-000000000001',
      roles: ['Admin'],
      permissions: ['*'],
      isAuthenticated: true
    };
  }

  const sessionCookie = cookieStore.get('eq_session_id')?.value;
  if (!sessionCookie) {
    return null;
  }

  const { data } = await serverApiFetch<{
    userId: string;
    email: string;
    displayName: string;
    sessionId: string;
    roles: string[];
    permissions: string[];
  }>('/api/v1/identity/sessions/current');

  if (!data) {
    return null;
  }

  return {
    actorId: data.userId,
    email: data.email,
    displayName: data.displayName,
    sessionId: data.sessionId,
    roles: data.roles,
    permissions: data.permissions,
    isAuthenticated: true
  };
}
