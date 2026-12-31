import { browserApiFetch } from '@/lib/api/browser-client';
import type {
  ZohoBiginAuthorizeUrl,
  ZohoBiginDataCenter,
  ZohoBiginPreflightReport,
  ZohoBiginStatus,
  ZohoBiginSyncRunResult
} from './zoho-bigin.types';

function makeKey(prefix: string): string {
  const rand = typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function'
    ? crypto.randomUUID()
    : `${Date.now()}-${Math.random().toString(36).slice(2)}`;
  return `${prefix}-${rand}`;
}

export function getZohoBiginStatus(): Promise<ZohoBiginStatus> {
  return browserApiFetch<ZohoBiginStatus>('/api/v1/integrations/zoho-bigin/status');
}

export function getZohoBiginAuthorizeUrl(
  dataCenter: ZohoBiginDataCenter,
  redirectUri?: string
): Promise<ZohoBiginAuthorizeUrl> {
  const params = new URLSearchParams({ dataCenter });
  if (redirectUri) params.set('redirectUri', redirectUri);
  return browserApiFetch<ZohoBiginAuthorizeUrl>(
    `/api/v1/integrations/zoho-bigin/oauth-authorize-url?${params.toString()}`
  );
}

export function connectZohoBigin(payload: {
  readonly dataCenter: ZohoBiginDataCenter;
  readonly authorizationCode: string;
  readonly redirectUri?: string | null;
  readonly isSelfClient: boolean;
}): Promise<ZohoBiginStatus> {
  return browserApiFetch<ZohoBiginStatus>('/api/v1/integrations/zoho-bigin/connect', {
    method: 'POST',
    headers: {
      'X-Requested-With': 'XmlHttpRequest',
      'Idempotency-Key': makeKey('zbigin-conn')
    },
    body: payload
  });
}

export function disconnectZohoBigin(): Promise<{ disconnected: boolean }> {
  return browserApiFetch<{ disconnected: boolean }>('/api/v1/integrations/zoho-bigin/connection', {
    method: 'DELETE',
    headers: { 'Idempotency-Key': makeKey('zbigin-disc') }
  });
}

export function runZohoBiginPreflight(): Promise<ZohoBiginPreflightReport> {
  return browserApiFetch<ZohoBiginPreflightReport>('/api/v1/integrations/zoho-bigin/preflight', {
    method: 'POST',
    headers: { 'Idempotency-Key': makeKey('zbigin-pf') }
  });
}

export function syncZohoBiginNow(fullBackfill = false): Promise<ZohoBiginSyncRunResult> {
  return browserApiFetch<ZohoBiginSyncRunResult>('/api/v1/integrations/zoho-bigin/sync', {
    method: 'POST',
    body: { fullBackfill }
  });
}
