import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type DeadLetterOutboxItemDto = ApiSchema<'DeadLetterOutboxItemDto'>;
export type OutboxReplayedDto = ApiSchema<'OutboxReplayedDto'>;

export function listDeadLetterOutbox(limit = 25) {
  return browserApiFetch<ReadonlyArray<DeadLetterOutboxItemDto>>(
    `/api/v1/governance/outbox/dead-letters?limit=${encodeURIComponent(String(limit))}`
  );
}

export function replayDeadLetterOutbox(outboxMessageId: string, auditReason: string) {
  return browserApiFetch<OutboxReplayedDto>(
    `/api/v1/governance/outbox/dead-letters/${encodeURIComponent(outboxMessageId)}/replay`,
    {
      method: 'POST',
      body: { auditReason },
      idempotencyPrefix: 'outbox-replay'
    }
  );
}
