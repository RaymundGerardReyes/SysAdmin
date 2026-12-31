'use client';

import { AccessibleField } from '@/components/forms/accessible-field';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import type { CrmScheduleCadence, CrmScheduleSourceKind } from '../api/crm-intelligence.types';

const IANA_ZONES = [
  'Asia/Manila',
  'Asia/Singapore',
  'Asia/Tokyo',
  'UTC',
  'Europe/London',
  'America/New_York',
  'America/Los_Angeles'
];

const WEEKDAYS = [
  { bit: 1 << 1, label: 'Mon' },
  { bit: 1 << 2, label: 'Tue' },
  { bit: 1 << 3, label: 'Wed' },
  { bit: 1 << 4, label: 'Thu' },
  { bit: 1 << 5, label: 'Fri' },
  { bit: 1 << 6, label: 'Sat' },
  { bit: 1 << 0, label: 'Sun' }
];

export interface CrmScheduleTimingState {
  readonly sourceKind: CrmScheduleSourceKind;
  readonly googleSheetId: string;
  readonly googleSheetTabName: string;
  readonly cadence: CrmScheduleCadence;
  readonly daysOfWeekMask: number;
  readonly localSendTime: string;
  readonly ianaTimeZone: string;
  readonly effectiveFromDate: string;
  readonly effectiveUntilDate: string;
  readonly rollingWindowDays: number;
}

export interface CrmScheduleTimingFieldsProps {
  readonly state: CrmScheduleTimingState;
  readonly onChange: (patch: Partial<CrmScheduleTimingState>) => void;
}

export function CrmScheduleTimingFields({ state, onChange }: CrmScheduleTimingFieldsProps) {
  const toggleDay = (bit: number) => {
    const next = (state.daysOfWeekMask & bit) !== 0
      ? state.daysOfWeekMask & ~bit
      : state.daysOfWeekMask | bit;
    onChange({ daysOfWeekMask: next });
  };

  return (
    <fieldset className="rounded-lg border border-border-subtle bg-surface-canvas p-3">
      <legend className="px-1.5 text-xs font-bold text-[#7A159D]">
        Automated Time-Frame Schedule (IANA Timezone-Bound)
      </legend>

      <div className="mb-3 flex flex-wrap gap-3 text-xs">
        <label className="inline-flex cursor-pointer items-center gap-1.5 font-semibold">
          <input
            type="radio"
            name="crm-sched-source"
            checked={state.sourceKind === 'ZohoBiginLiveApi'}
            onChange={() => onChange({ sourceKind: 'ZohoBiginLiveApi' })}
            className="accent-[#7A159D]"
          />
          Pull Live Data from Zoho Bigin API Gateway (Recommended)
        </label>
        <label className="inline-flex cursor-pointer items-center gap-1.5 font-semibold">
          <input
            type="radio"
            name="crm-sched-source"
            checked={state.sourceKind === 'StagedFile'}
            onChange={() => onChange({ sourceKind: 'StagedFile' })}
            className="accent-[#7A159D]"
          />
          Use Current Uploaded File (Staged Snapshot)
        </label>
        <label className="inline-flex cursor-pointer items-center gap-1.5 font-semibold">
          <input
            type="radio"
            name="crm-sched-source"
            checked={state.sourceKind === 'GoogleSheet'}
            onChange={() => onChange({ sourceKind: 'GoogleSheet' })}
            className="accent-[#7A159D]"
          />
          Pull Live Rows from Linked Google Sheet
        </label>
      </div>

      {state.sourceKind === 'GoogleSheet' ? (
        <div className="mb-3 grid grid-cols-1 gap-2 md:grid-cols-2">
          <AccessibleField id="crm-sched-sheet-id" label="Google Spreadsheet ID" required>
            {(aria) => (
              <Input
                {...aria}
                disableAutocorrect
                placeholder="1BxiMVs0XRA5nFMdKvBdBZjgmUUqptlbs74OgvE2upms"
                value={state.googleSheetId}
                onChange={(e) => onChange({ googleSheetId: e.target.value })}
              />
            )}
          </AccessibleField>
          <AccessibleField id="crm-sched-sheet-tab" label="Worksheet Tab Name (optional)">
            {(aria) => (
              <Input
                {...aria}
                disableAutocorrect
                placeholder="Tasks or Audit Logs"
                value={state.googleSheetTabName}
                onChange={(e) => onChange({ googleSheetTabName: e.target.value })}
              />
            )}
          </AccessibleField>
        </div>
      ) : null}

      <div className="mb-3 flex flex-wrap gap-3 text-xs" role="radiogroup" aria-label="Schedule cadence">
        {(['Once', 'Daily', 'Weekly', 'Monthly'] as const).map((c) => (
          <label key={c} className="inline-flex cursor-pointer items-center gap-1.5 rounded-md border border-border-subtle bg-surface-card px-2.5 py-1.5 font-semibold">
            <input
              type="radio"
              name="crm-sched-cadence"
              checked={state.cadence === c}
              onChange={() => onChange({ cadence: c })}
              className="accent-[#7A159D]"
            />
            {c}
          </label>
        ))}
      </div>

      {state.cadence === 'Weekly' ? (
        <div className="mb-3 flex flex-wrap gap-2 text-xs" aria-label="Days of week">
          {WEEKDAYS.map((d) => {
            const checked = (state.daysOfWeekMask & d.bit) !== 0;
            return (
              <label key={d.label} className="inline-flex cursor-pointer items-center gap-1 rounded-md border border-border-subtle bg-surface-card px-2 py-1 font-semibold">
                <input type="checkbox" checked={checked} onChange={() => toggleDay(d.bit)} className="accent-[#7A159D]" />
                {d.label}
              </label>
            );
          })}
        </div>
      ) : null}

      <div className="grid grid-cols-1 gap-2 md:grid-cols-2 lg:grid-cols-5">
        <AccessibleField id="crm-sched-time" label="Send Time (Local)" required>
          {(aria) => (
            <Input {...aria} type="time" value={state.localSendTime} onChange={(e) => onChange({ localSendTime: e.target.value })} />
          )}
        </AccessibleField>
        <AccessibleField id="crm-sched-tz" label="IANA Time Zone" required>
          {(aria) => (
            <Select
              {...aria}
              value={state.ianaTimeZone}
              onChange={(e) => onChange({ ianaTimeZone: e.target.value })}
              options={IANA_ZONES.map((z) => ({ value: z, label: z }))}
            />
          )}
        </AccessibleField>
        <AccessibleField id="crm-sched-from" label="Effective From" required>
          {(aria) => (
            <Input {...aria} type="date" value={state.effectiveFromDate} onChange={(e) => onChange({ effectiveFromDate: e.target.value })} />
          )}
        </AccessibleField>
        <AccessibleField id="crm-sched-until" label="Effective Until">
          {(aria) => (
            <Input {...aria} type="date" value={state.effectiveUntilDate} onChange={(e) => onChange({ effectiveUntilDate: e.target.value })} />
          )}
        </AccessibleField>
        <AccessibleField id="crm-sched-rolling" label="Rolling Window (Days)">
          {(aria) => (
            <Input
              {...aria}
              type="number"
              min={1}
              max={366}
              value={String(state.rollingWindowDays)}
              onChange={(e) => onChange({ rollingWindowDays: Math.max(1, Number(e.target.value) || 7) })}
            />
          )}
        </AccessibleField>
      </div>
    </fieldset>
  );
}
