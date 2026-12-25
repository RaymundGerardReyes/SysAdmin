import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type OverviewDashboardDto = ApiSchema<'OverviewDashboardDto'>;
export type RankedSearchResultDto = ApiSchema<'RankedSearchResultDto'>;
export type RankedSearchHitDto = ApiSchema<'RankedSearchHitDto'>;
export type ExportSummarySheetRequest = ApiSchema<'ExportSummarySheetRequest'>;
export type ReportingExportDispatchDto = ApiSchema<'ReportingExportDispatchDto'>;

export function getWorkspaceOverview() {
  return browserApiFetch<OverviewDashboardDto>('/api/v1/reporting/overview');
}

export function executeAuthorizedRankedSearch(q: string, category?: string) {
  const query = new URLSearchParams({ q });
  if (category) query.set('category', category);
  return browserApiFetch<RankedSearchResultDto>(`/api/v1/reporting/search?${query.toString()}`);
}

export function exportReportingSummarySheet(payload: ExportSummarySheetRequest) {
  return browserApiFetch<ReportingExportDispatchDto>('/api/v1/reporting/exports/sheet', {
    method: 'POST',
    body: payload,
    idempotencyPrefix: 'rpt-export'
  });
}
