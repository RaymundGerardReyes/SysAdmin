import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type HiddenSectionDto = ApiSchema<'HiddenSectionDto'>;
export type HideSectionsRequest = ApiSchema<'HideSectionsRequest'>;
export type HideHeadingSectionsResultDto = ApiSchema<'HideHeadingSectionsResultDto'>;
export type RestoreSectionRequest = ApiSchema<'RestoreSectionRequest'>;
export type RestoreHeadingSectionResultDto = ApiSchema<'RestoreHeadingSectionResultDto'>;

export function listHiddenSections(documentKey: string) {
  return browserApiFetch<ReadonlyArray<HiddenSectionDto>>(
    `/api/v1/governance/section-visibility/hidden?documentKey=${encodeURIComponent(documentKey)}`
  );
}

export function hideHeadingSections(payload: HideSectionsRequest) {
  return browserApiFetch<HideHeadingSectionsResultDto>('/api/v1/governance/section-visibility/hide', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'sec-hide'
  });
}

export function restoreHeadingSection(payload: RestoreSectionRequest) {
  return browserApiFetch<RestoreHeadingSectionResultDto>('/api/v1/governance/section-visibility/restore', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'sec-restore'
  });
}
