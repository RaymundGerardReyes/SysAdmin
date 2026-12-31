import { ApiClientError, browserApiFetch } from '@/lib/api/browser-client';
import { translateProblemDetails } from '@/lib/api/error-translator';
import type {
  CrmActivityReport,
  CrmBinaryFormat,
  UpcomingItinerariesReport
} from './crm-intelligence.types';

export interface UpcomingItinerariesPayload {
  readonly fileName?: string;
  readonly fileBase64?: string;
  readonly startDate: string;
  readonly endDate: string;
  readonly excludedOwners?: readonly string[];
  readonly includedOwners?: readonly string[];
  readonly actorPurposes?: Record<string, string>;
  readonly useZohoBiginLive?: boolean;
}

export interface CrmActivityLogsPayload {
  readonly auditFileName?: string;
  readonly auditFileBase64?: string;
  readonly activityStart: string;
  readonly activityDays: number;
  readonly planningStart: string;
  readonly planningEnd: string;
  readonly lowThreshold: number;
  readonly scheduleFileName?: string | null;
  readonly scheduleFileBase64?: string | null;
  readonly planCompleteConfirmed: boolean;
  readonly excludedDoneBy?: readonly string[];
  readonly selectedPerson?: string | null;
  readonly includedDoneBy?: readonly string[];
  readonly actorPurposes?: Record<string, string>;
  readonly useZohoBiginLive?: boolean;
}

export function parseExclusionList(raw: string): string[] {
  return raw
    .split(/[\n,;]+/)
    .map((s) => s.trim())
    .filter((s) => s.length > 0);
}

export async function readFileAsBase64(file: File): Promise<string> {
  const buffer = await file.arrayBuffer();
  const bytes = new Uint8Array(buffer);
  let binary = '';
  const chunkSize = 0x8000;
  for (let i = 0; i < bytes.length; i += chunkSize) {
    binary += String.fromCharCode(...bytes.subarray(i, i + chunkSize));
  }
  return btoa(binary);
}

export function analyzeUpcomingItineraries(
  payload: UpcomingItinerariesPayload
): Promise<UpcomingItinerariesReport> {
  return browserApiFetch<UpcomingItinerariesReport>(
    '/api/v1/reporting/crm/upcoming-itineraries/analyze',
    { method: 'POST', body: payload }
  );
}

export function analyzeCrmActivityLogs(
  payload: CrmActivityLogsPayload
): Promise<CrmActivityReport> {
  return browserApiFetch<CrmActivityReport>(
    '/api/v1/reporting/crm/activity-logs/analyze',
    { method: 'POST', body: payload }
  );
}

function extractFilename(disposition: string | null, fallback: string): string {
  if (!disposition) return fallback;
  const utf8Match = /filename\*=UTF-8''([^;]+)/i.exec(disposition);
  if (utf8Match?.[1]) return decodeURIComponent(utf8Match[1].trim());
  const plainMatch = /filename="?([^";]+)"?/i.exec(disposition);
  return plainMatch?.[1]?.trim() || fallback;
}

async function postBinaryExport(
  url: string,
  body: Record<string, unknown>,
  fallbackName: string,
  format: CrmBinaryFormat
): Promise<{ fileName: string; byteLength: number }> {
  const resp = await fetch(url, {
    method: 'POST',
    credentials: 'same-origin',
    cache: 'no-store',
    headers: { 'Content-Type': 'application/json', 'X-Requested-With': 'XMLHttpRequest' },
    body: JSON.stringify(body)
  });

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

export function downloadUpcomingItinerariesExport(
  payload: UpcomingItinerariesPayload,
  format: CrmBinaryFormat
): Promise<{ fileName: string; byteLength: number }> {
  return postBinaryExport(
    '/api/v1/reporting/crm/upcoming-itineraries/export',
    { ...payload, format },
    `EduQuest_Upcoming_Itineraries.${format}`,
    format
  );
}

export function downloadCrmActivityLogsExport(
  payload: CrmActivityLogsPayload,
  format: CrmBinaryFormat
): Promise<{ fileName: string; byteLength: number }> {
  return postBinaryExport(
    '/api/v1/reporting/crm/activity-logs/export',
    { ...payload, format },
    `EduQuest_Activity_Logs.${format}`,
    format
  );
}
