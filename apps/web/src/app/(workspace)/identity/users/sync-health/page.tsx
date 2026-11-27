import { serverApiFetch } from '@/lib/api/server-fetch';
import { LoginRegistrySyncCard } from '@/features/identity/users/components/login-registry-sync-card';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function IdentitySyncHealthPage() {
  const { data } = await serverApiFetch<ApiSchema<'LoginRegistrySyncHealthDto'>>(
    '/api/v1/migration/login-registry-sync/health'
  );

  const health = data ?? {
    trackedShadowRowCount: 0,
    lastObservedAtUtc: null,
    status: 'AwaitingFirstSync'
  };

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Login Registry Sync Health
      </h1>
      <LoginRegistrySyncCard initialHealth={health} />
    </div>
  );
}
