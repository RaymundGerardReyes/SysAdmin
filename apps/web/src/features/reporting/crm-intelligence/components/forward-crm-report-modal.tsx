'use client';

import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import type { EntityComboboxOption } from '@/components/ui/entity-combobox';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  getGoogleChatStatus,
  listGoogleChatSpaces,
  type GoogleChatSpace
} from '@/features/integrations/google-chat/api/google-chat-inbox.client';
import {
  createCrmAutoSendSchedule,
  fetchDirectoryRecipients,
  forwardCrmReportToChat,
  inspectSpaceViewerAlignment,
  type DirectoryRecipientOption
} from '../api/crm-distribution.client';
import type { CrmDistributionFilterSnapshot, CrmSpaceViewerAlignment } from '../api/crm-distribution.types';
import type {
  CrmBinaryFormat,
  CrmDeliveryVisibilityMode,
  CrmDiscoveredActor,
  CrmReportKind
} from '../api/crm-intelligence.types';
import { CrmScheduleTimingFields, type CrmScheduleTimingState } from './crm-schedule-timing-fields';
import { CrmViewerAllowlistPicker } from './crm-viewer-allowlist-picker';
import { CrmVisibilityPolicyFieldset } from './crm-visibility-policy-fieldset';

export interface ForwardCrmReportModalProps {
  readonly open: boolean;
  readonly onClose: () => void;
  readonly reportKind: CrmReportKind;
  readonly defaultTitle: string;
  readonly defaultPurpose: string;
  readonly useZohoBiginLive?: boolean;
  readonly primaryFileName: string;
  readonly readPrimaryBase64: () => Promise<string>;
  readonly scheduleFileName?: string | null;
  readonly readScheduleBase64?: () => Promise<string | null>;
  readonly filter: CrmDistributionFilterSnapshot;
  readonly discoveredActors: readonly CrmDiscoveredActor[];
  readonly onDispatched: (summary: string) => void;
}

export function ForwardCrmReportModal(props: ForwardCrmReportModalProps) {
  const todayIso = new Date().toISOString().slice(0, 10);
  const [title, setTitle] = useState(props.defaultTitle);
  const [purpose, setPurpose] = useState(props.defaultPurpose);
  const [formats, setFormats] = useState<CrmBinaryFormat[]>(['xlsx']);
  const [visibilityMode, setVisibilityMode] = useState<CrmDeliveryVisibilityMode>('RestrictedPortalVaultLink');
  const [targetSpace, setTargetSpace] = useState('');
  const [viewerEmails, setViewerEmails] = useState<string[]>([]);
  const [selfScopeDm, setSelfScopeDm] = useState(false);
  const [coverMessage, setCoverMessage] = useState('');
  const [retentionDays, setRetentionDays] = useState(30);
  const [dispatchTiming, setDispatchTiming] = useState<'now' | 'schedule'>('now');
  const [timing, setTiming] = useState<CrmScheduleTimingState>({
    sourceKind: props.useZohoBiginLive ? 'ZohoBiginLiveApi' : 'StagedFile',
    googleSheetId: '', googleSheetTabName: '',
    cadence: 'Weekly', daysOfWeekMask: 1 << 1, localSendTime: '08:00',
    ianaTimeZone: 'Asia/Manila', effectiveFromDate: todayIso, effectiveUntilDate: '', rollingWindowDays: 7
  });

  const [chatConnected, setChatConnected] = useState<boolean | null>(null);
  const [spaces, setSpaces] = useState<readonly GoogleChatSpace[]>([]);
  const [directory, setDirectory] = useState<readonly DirectoryRecipientOption[]>([]);
  const [alignment, setAlignment] = useState<CrmSpaceViewerAlignment | null>(null);
  const [busy, setBusy] = useState(false);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  useEffect(() => {
    if (!props.open) return;
    setTitle(props.defaultTitle);
    setPurpose(props.defaultPurpose);
    setApiError(null);
    setAlignment(null);
    void (async () => {
      const [statusRes, dirRes] = await Promise.all([
        getGoogleChatStatus().catch(() => null),
        fetchDirectoryRecipients()
      ]);
      setDirectory(dirRes);
      const connected = Boolean(statusRes?.isConnected);
      setChatConnected(connected);
      if (connected) {
        const sp = await listGoogleChatSpaces(50).catch(() => null);
        if (sp?.spaces) setSpaces(sp.spaces);
      }
    })();
  }, [props.open, props.defaultTitle, props.defaultPurpose]);

  const includedStaffEmails = useMemo(
    () => props.discoveredActors.filter((a) => a.isIncluded && a.matchedWorkEmail).map((a) => a.matchedWorkEmail!),
    [props.discoveredActors]
  );

  const spaceOptions = useMemo<EntityComboboxOption[]>(
    () => spaces.map((s) => ({
      value: s.spaceName, label: s.displayName, code: s.spaceType, subtitle: s.spaceName,
      searchKeywords: `${s.displayName} ${s.spaceId} ${s.spaceType}`
    })),
    [spaces]
  );

  const handleCheckAlignment = async () => {
    if (!targetSpace) return;
    setApiError(null);
    try {
      setAlignment(await inspectSpaceViewerAlignment(targetSpace, viewerEmails));
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Could not inspect Space members.' }, 500));
    }
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (busy) return;
    setApiError(null);
    setBusy(true);
    try {
      const primaryB64 = await props.readPrimaryBase64();
      const schedB64 = props.readScheduleBase64 ? await props.readScheduleBase64() : null;
      const space = visibilityMode === 'DirectMessagePerAuthorizedEmail' ? null : targetSpace;
      const common = {
        reportKind: props.reportKind, title, purposeSummary: purpose, filter: props.filter,
        formats, visibilityMode, targetSpaceName: space, authorizedViewerEmails: viewerEmails,
        selfScopePerRecipientDm: selfScopeDm, retentionDays
      };

      if (dispatchTiming === 'now') {
        const res = await forwardCrmReportToChat({
          ...common,
          useZohoBiginLive: Boolean(props.useZohoBiginLive),
          primaryFileName: props.primaryFileName,
          primaryFileBase64: props.useZohoBiginLive ? null : primaryB64,
          scheduleFileName: props.scheduleFileName ?? null,
          scheduleFileBase64: props.useZohoBiginLive ? null : schedB64,
          coverMessage: coverMessage || null
        });
        props.onDispatched(`Queued Google Chat forward (${res.deliveryBusinessId}) for ${res.includedActors.length} included staff.`);
      } else {
        const isStaged = timing.sourceKind === 'StagedFile';
        const isSheet = timing.sourceKind === 'GoogleSheet';
        const res = await createCrmAutoSendSchedule({
          ...common, sourceKind: timing.sourceKind,
          stagedFileName: isStaged ? props.primaryFileName : null,
          stagedFileBase64: isStaged ? primaryB64 : null,
          stagedScheduleFileName: isStaged ? (props.scheduleFileName ?? null) : null,
          stagedScheduleFileBase64: isStaged ? schedB64 : null,
          googleSheetId: isSheet ? timing.googleSheetId : null,
          googleSheetTabName: isSheet ? timing.googleSheetTabName : null,
          coverMessageTemplate: coverMessage || null, cadence: timing.cadence,
          daysOfWeekMask: timing.daysOfWeekMask, localSendTime: timing.localSendTime,
          ianaTimeZone: timing.ianaTimeZone, effectiveFromDate: timing.effectiveFromDate,
          effectiveUntilDate: timing.effectiveUntilDate || null, rollingWindowDays: timing.rollingWindowDays
        });
        props.onDispatched(`Created automated schedule ${res.scheduleBusinessId} (${res.cadence} at ${res.localSendTime} ${res.ianaTimeZone}).`);
      }
      props.onClose();
    } catch (err) {
      setApiError(err instanceof ApiClientError ? err.translated : translateProblemDetails({ detail: 'Failed to submit Google Chat forward.' }, 500));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog
      open={props.open}
      onClose={props.onClose}
      title="Forward or Schedule to Google Chat"
      description="Send filtered .xlsx/.csv/.pdf reports directly to Google Chat with email-based view control or configure a timezone-bound auto-send schedule."
    >
      <form onSubmit={(e) => void handleSubmit(e)} className="flex max-w-3xl flex-col gap-4">
        <UnderstandableErrorSummary error={apiError} />
        {chatConnected === false ? (
          <AlertBanner tone="warning" title="Personal Google Chat OAuth is not connected">
            Connect your Google Chat Inbox using the floating widget in the bottom-right corner before dispatching attachments.
          </AlertBanner>
        ) : null}

        <div className="grid grid-cols-1 gap-3 md:grid-cols-2">
          <AccessibleField id="crm-fwd-title" label="Delivery / Schedule Title" required>
            {(aria) => <Input {...aria} value={title} onChange={(e) => setTitle(e.target.value)} />}
          </AccessibleField>
          <AccessibleField id="crm-fwd-purpose" label="Purpose / Scope Summary">
            {(aria) => <Input {...aria} value={purpose} onChange={(e) => setPurpose(e.target.value)} />}
          </AccessibleField>
        </div>

        <CrmVisibilityPolicyFieldset
          formats={formats}
          onToggleFormat={(fmt) => setFormats((prev) => prev.includes(fmt) ? prev.filter((f) => f !== fmt) : [...prev, fmt])}
          visibilityMode={visibilityMode} onChangeMode={setVisibilityMode}
          selfScopeDm={selfScopeDm} onChangeSelfScopeDm={setSelfScopeDm}
          targetSpace={targetSpace} onChangeTargetSpace={setTargetSpace}
          spaceOptions={spaceOptions} alignment={alignment}
          onCheckAlignment={() => void handleCheckAlignment()}
        />

        <CrmViewerAllowlistPicker emails={viewerEmails} directoryOptions={directory} includedStaffEmails={includedStaffEmails} onChange={setViewerEmails} />

        <div className="flex flex-wrap items-center gap-4 text-xs">
          <label className="inline-flex cursor-pointer items-center gap-1.5 font-bold">
            <input type="radio" name="crm-timing" checked={dispatchTiming === 'now'} onChange={() => setDispatchTiming('now')} className="accent-[#7A159D]" />
            Send Immediately
          </label>
          <label className="inline-flex cursor-pointer items-center gap-1.5 font-bold">
            <input type="radio" name="crm-timing" checked={dispatchTiming === 'schedule'} onChange={() => setDispatchTiming('schedule')} className="accent-[#7A159D]" />
            Create Automated Time-Frame Schedule
          </label>
          <label className="ml-auto inline-flex items-center gap-1.5">
            Retention (days):
            <Input type="number" min={1} max={90} value={String(retentionDays)} onChange={(e) => setRetentionDays(Math.max(1, Math.min(90, Number(e.target.value) || 30)))} className="w-20" />
          </label>
        </div>

        {dispatchTiming === 'schedule' ? (
          <CrmScheduleTimingFields state={timing} onChange={(patch) => setTiming((prev) => ({ ...prev, ...patch }))} />
        ) : null}

        <AccessibleField id="crm-cover-msg" label="Optional Briefing Note for Google Chat">
          {(aria) => (
            <textarea {...aria} rows={2} value={coverMessage} onChange={(e) => setCoverMessage(e.target.value)} placeholder="Add executive context or action items..." className="w-full rounded-lg border border-border-subtle bg-surface-canvas p-2 text-xs" />
          )}
        </AccessibleField>

        <div className="flex justify-end gap-2 border-t border-border-subtle pt-3">
          <Button type="button" onClick={props.onClose}>Cancel</Button>
          <Button type="submit" variant="primary" disabled={busy || formats.length === 0}>
            {busy ? 'Submitting...' : dispatchTiming === 'now' ? 'Forward to Google Chat Now' : 'Save Auto-Send Schedule'}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}
