import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type AuditChangeDto = ApiSchema<'AuditChangeDto'>;
export type AuditEventSummaryDto = ApiSchema<'AuditEventSummaryDto'>;
export type AuditEventDetailDto = ApiSchema<'AuditEventDetailDto'>;
export type CursorPageOfAuditEventSummaryDto = ApiSchema<'CursorPageOfAuditEventSummaryDto'>;

export interface AuditSearchParams {
  readonly entityType?: string;
  readonly entityId?: string;
  readonly actorId?: string;
  readonly cursor?: string;
}

export function searchAuditEvents(params: AuditSearchParams = {}) {
  const query = new URLSearchParams();
  if (params.entityType) query.set('targetEntityType', params.entityType);
  if (params.entityId) query.set('targetEntityId', params.entityId);
  if (params.actorId) query.set('actorId', params.actorId);
  if (params.cursor) query.set('cursor', params.cursor);
  const qs = query.toString();
  return browserApiFetch<CursorPageOfAuditEventSummaryDto>(
    `/api/v1/governance/audit/events${qs ? `?${qs}` : ''}`
  );
}

export function getAuditEventById(auditEventId: string) {
  return browserApiFetch<AuditEventDetailDto>(
    `/api/v1/governance/audit/events/${encodeURIComponent(auditEventId)}`
  );
}
