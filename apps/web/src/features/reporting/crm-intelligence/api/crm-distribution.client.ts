import { ApiClientError, browserApiFetch } from '@/lib/api/browser-client';
import { translateProblemDetails } from '@/lib/api/error-translator';
import type {
  CreateCrmSchedulePayload,
  CrmAutoSendSchedule,
  CrmReportDelivery,
  CrmSharedReportDetail,
  CrmSpaceViewerAlignment,
  ForwardCrmReportPayload
} from './crm-distribution.types';
import type { CrmBinaryFormat } from './crm-intelligence.types';

function makeKey(prefix: string): string {
  const rand = typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function'
    ? crypto.randomUUID()
    : `${Date.now()}-${Math.random().toString(36).slice(2)}`;
  return `${prefix}-${rand}`;
}

export function forwardCrmReportToChat(payload: ForwardCrmReportPayload): Promise<CrmReportDelivery> {
  return browserApiFetch<CrmReportDelivery>('/api/v1/reporting/crm/forward', {
    method: 'POST',
    headers: { 'Idempotency-Key': makeKey('crm-fwd') },
    body: JSON.stringify(payload)
  });
}

export function inspectSpaceViewerAlignment(
  spaceId: string,
  allowlistedEmails: readonly string[]
): Promise<CrmSpaceViewerAlignment> {
  const cleanId = spaceId.replace(/^spaces\//i, '');
  return browserApiFetch<CrmSpaceViewerAlignment>(
    `/api/v1/reporting/crm/spaces/${encodeURIComponent(cleanId)}/viewer-alignment`,
    { method: 'POST', body: JSON.stringify({ allowlistedEmails }) }
  );
}

export function listCrmAutoSendSchedules(): Promise<readonly CrmAutoSendSchedule[]> {
  return browserApiFetch<readonly CrmAutoSendSchedule[]>('/api/v1/reporting/crm/schedules');
}

export function createCrmAutoSendSchedule(payload: CreateCrmSchedulePayload): Promise<CrmAutoSendSchedule> {
  return browserApiFetch<CrmAutoSendSchedule>('/api/v1/reporting/crm/schedules', {
    method: 'POST',
    headers: { 'Idempotency-Key': makeKey('crm-sch') },
    body: JSON.stringify(payload)
  });
}

export function toggleCrmAutoSendScheduleStatus(scheduleId: string, pause: boolean): Promise<CrmAutoSendSchedule> {
  return browserApiFetch<CrmAutoSendSchedule>(
    `/api/v1/reporting/crm/schedules/${encodeURIComponent(scheduleId)}/status`,
    {
      method: 'POST',
      headers: { 'Idempotency-Key': makeKey('crm-tog') },
      body: JSON.stringify({ pause })
    }
  );
}

export function triggerCrmAutoSendScheduleNow(scheduleId: string): Promise<CrmAutoSendSchedule> {
  return browserApiFetch<CrmAutoSendSchedule>(
    `/api/v1/reporting/crm/schedules/${encodeURIComponent(scheduleId)}/run-now`,
    { method: 'POST', headers: { 'Idempotency-Key': makeKey('crm-run') } }
  );
}

export function listCrmReportDeliveries(): Promise<readonly CrmReportDelivery[]> {
  return browserApiFetch<readonly CrmReportDelivery[]>('/api/v1/reporting/crm/deliveries');
}

export function getSharedCrmReport(deliveryId: string): Promise<CrmSharedReportDetail> {
  return browserApiFetch<CrmSharedReportDetail>(
    `/api/v1/reporting/crm/shared/${encodeURIComponent(deliveryId)}`
  );
}

export async function downloadSharedCrmReportFile(
  deliveryId: string,
  format?: CrmBinaryFormat | string
): Promise<{ fileName: string; byteLength: number }> {
  const qs = format ? `?format=${encodeURIComponent(format)}` : '';
  const resp = await fetch(`/api/v1/reporting/crm/shared/${encodeURIComponent(deliveryId)}/download${qs}`, {
    method: 'GET',
    credentials: 'same-origin',
    cache: 'no-store'
  });

  if (!resp.ok) {
    let payload: unknown = null;
    try { payload = await resp.json(); }
    catch { payload = { detail: `Failed to download shared report (HTTP ${resp.status}).` }; }
    throw new ApiClientError(translateProblemDetails(payload, resp.status));
  }

  const blob = await resp.blob();
  const disp = resp.headers.get('content-disposition');
  const utf8 = disp ? /filename\*=UTF-8''([^;]+)/i.exec(disp)?.[1] : null;
  const plain = disp ? /filename="?([^";]+)"?/i.exec(disp)?.[1] : null;
  const fileName = utf8 ? decodeURIComponent(utf8.trim()) : (plain?.trim() || `EduQuest_Shared_Report.${format || 'xlsx'}`);

  const url = URL.createObjectURL(blob);
  try {
    const a = document.createElement('a');
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
  } finally {
    URL.revokeObjectURL(url);
  }
  return { fileName, byteLength: blob.size };
}

export interface DirectoryRecipientOption {
  readonly email: string;
  readonly displayName: string;
  readonly code: string;
  readonly department: string;
}

export async function fetchDirectoryRecipients(): Promise<readonly DirectoryRecipientOption[]> {
  try {
    const res = await browserApiFetch<{
      items?: ReadonlyArray<{
        workEmail?: string;
        derivedFullName?: string;
        businessId?: string;
        departmentName?: string;
      }>;
    }>('/api/v1/core/employees?pageSize=100');

    return (res.items ?? [])
      .filter((e) => Boolean(e.workEmail))
      .map((e) => ({
        email: (e.workEmail ?? '').trim().toLowerCase(),
        displayName: e.derivedFullName ?? e.workEmail ?? '',
        code: e.businessId ?? '',
        department: e.departmentName ?? ''
      }));
  } catch {
    return [];
  }
}

export function formatUtcInZone(isoUtc: string, ianaTimeZone: string): string {
  try {
    return new Intl.DateTimeFormat('en-US', {
      timeZone: ianaTimeZone,
      weekday: 'short',
      month: 'short',
      day: '2-digit',
      hour: 'numeric',
      minute: '2-digit',
      timeZoneName: 'short'
    }).format(new Date(isoUtc));
  } catch {
    return isoUtc;
  }
}
