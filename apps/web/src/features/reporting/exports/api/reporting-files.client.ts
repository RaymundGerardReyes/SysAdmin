import { ApiClientError, browserApiFetch } from '@/lib/api/browser-client';
import { translateProblemDetails } from '@/lib/api/error-translator';

export type ReportFileKey = 'users-access-summary' | 'monthly-system-purchases';
export type ReportFileFormat = 'xlsx' | 'csv' | 'pdf' | 'docx';

export interface ReportKpiItem {
  readonly label: string;
  readonly value: string;
  readonly detail: string | null;
}

export interface ReportPreviewResponse {
  readonly reportKey: string;
  readonly title: string;
  readonly subtitle: string;
  readonly periodLabel: string;
  readonly primaryRowCount: number;
  readonly sectionCount: number;
  readonly kpis: readonly ReportKpiItem[];
  readonly generatedAtUtc: string;
}

export interface ReportFileFilterParams {
  readonly reportKey: ReportFileKey;
  readonly year?: number;
  readonly month?: number;
  readonly includeInactive?: boolean;
  readonly includeVoided?: boolean;
}

function buildFilterQueryString(params: ReportFileFilterParams, format?: ReportFileFormat): string {
  const qs = new URLSearchParams();
  if (format) qs.set('format', format);
  if (params.year) qs.set('year', String(params.year));
  if (params.month) qs.set('month', String(params.month));
  if (params.includeInactive) qs.set('includeInactive', 'true');
  if (params.includeVoided) qs.set('includeVoided', 'true');
  return qs.toString();
}

export function previewReportExport(params: ReportFileFilterParams): Promise<ReportPreviewResponse> {
  const qs = buildFilterQueryString(params);
  return browserApiFetch<ReportPreviewResponse>(
    `/api/v1/reporting/exports/files/${encodeURIComponent(params.reportKey)}/preview${qs ? `?${qs}` : ''}`
  );
}

function extractFilename(disposition: string | null, fallback: string): string {
  if (!disposition) return fallback;
  const utf8Match = /filename\*=UTF-8''([^;]+)/i.exec(disposition);
  if (utf8Match?.[1]) return decodeURIComponent(utf8Match[1].trim());
  const plainMatch = /filename="?([^";]+)"?/i.exec(disposition);
  return plainMatch?.[1]?.trim() || fallback;
}

export async function downloadReportFile(
  params: ReportFileFilterParams,
  format: ReportFileFormat
): Promise<{ fileName: string; byteLength: number }> {
  const qs = buildFilterQueryString(params, format);
  const url = `/api/v1/reporting/exports/files/${encodeURIComponent(params.reportKey)}?${qs}`;
  const resp = await fetch(url, { method: 'GET', credentials: 'same-origin', cache: 'no-store' });

  if (!resp.ok) {
    let payload: unknown = null;
    try {
      payload = await resp.json();
    } catch {
      payload = { detail: `Failed to export ${format.toUpperCase()} report (HTTP ${resp.status}).` };
    }
    throw new ApiClientError(translateProblemDetails(payload, resp.status));
  }

  const blob = await resp.blob();
  const fallbackName = `eduquest-${params.reportKey}.${format}`;
  const fileName = extractFilename(resp.headers.get('content-disposition'), fallbackName);

  const objectUrl = URL.createObjectURL(blob);
  try {
    const link = document.createElement('a');
    link.href = objectUrl;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
  } finally {
    URL.revokeObjectURL(objectUrl);
  }

  return { fileName, byteLength: blob.size };
}
