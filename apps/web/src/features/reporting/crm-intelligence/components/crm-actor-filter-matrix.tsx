'use client';

import { useMemo, useState } from 'react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import type { CrmDiscoveredActor } from '../api/crm-intelligence.types';
import './crm-intelligence.css';

const INCLUDED_PURPOSES = [
  'Weekly Itinerary Briefing',
  'Talk KPI Review',
  'Coaching Follow-Up',
  'Department Rollup',
  'Executive Visibility'
];

const EXCLUDED_PURPOSES = [
  'Excluded: Executive / Non-Quota',
  'Excluded: Admin / System Account',
  'Excluded: On Leave / Inactive',
  'Excluded: Out of Scope Department'
];

export interface CrmActorFilterMatrixProps {
  readonly actors: readonly CrmDiscoveredActor[];
  readonly includedNames: readonly string[];
  readonly actorPurposes: Record<string, string>;
  readonly metricLabel: string;
  readonly busy: boolean;
  readonly onChangeSelection: (nextIncluded: string[], nextPurposes: Record<string, string>) => void;
  readonly onApplyFilter: () => void;
}

export function CrmActorFilterMatrix({
  actors,
  includedNames,
  actorPurposes,
  metricLabel,
  busy,
  onChangeSelection,
  onApplyFilter
}: CrmActorFilterMatrixProps) {
  const [query, setQuery] = useState('');
  const includedSet = useMemo(() => new Set(includedNames.map((n) => n.toLowerCase())), [includedNames]);

  const filtered = useMemo(() => {
    const q = query.trim().toLowerCase();
    if (!q) return actors;
    return actors.filter((a) =>
      a.crmName.toLowerCase().includes(q) ||
      (a.matchedWorkEmail ?? '').toLowerCase().includes(q) ||
      (a.departmentName ?? '').toLowerCase().includes(q) ||
      (a.employeeBusinessId ?? '').toLowerCase().includes(q)
    );
  }, [actors, query]);

  const toggleActor = (crmName: string, checked: boolean) => {
    const nextSet = new Set(includedNames);
    if (checked) {
      nextSet.add(crmName);
    } else {
      for (const n of Array.from(nextSet)) {
        if (n.toLowerCase() === crmName.toLowerCase()) nextSet.delete(n);
      }
    }
    const nextPurposes = {
      ...actorPurposes,
      [crmName]: checked ? INCLUDED_PURPOSES[0] : EXCLUDED_PURPOSES[0]
    };
    onChangeSelection(Array.from(nextSet), nextPurposes);
  };

  const setPurpose = (crmName: string, purpose: string) => {
    onChangeSelection([...includedNames], { ...actorPurposes, [crmName]: purpose });
  };

  const applyPreset = (mode: 'all' | 'none' | 'matched' | 'active' | 'invert') => {
    const nextIncluded = actors
      .filter((a) => {
        if (mode === 'all') return true;
        if (mode === 'none') return false;
        if (mode === 'matched') return Boolean(a.matchedWorkEmail);
        if (mode === 'active') return a.metricCount > 0;
        return !includedSet.has(a.crmName.toLowerCase());
      })
      .map((a) => a.crmName);

    const nextSet = new Set(nextIncluded.map((n) => n.toLowerCase()));
    const nextPurposes = { ...actorPurposes };
    for (const a of actors) {
      if (!nextPurposes[a.crmName]) {
        nextPurposes[a.crmName] = nextSet.has(a.crmName.toLowerCase()) ? INCLUDED_PURPOSES[0] : EXCLUDED_PURPOSES[0];
      }
    }
    onChangeSelection(nextIncluded, nextPurposes);
  };

  if (actors.length === 0) return null;

  const includedCount = actors.filter((a) => includedSet.has(a.crmName.toLowerCase())).length;
  const excludedCount = actors.length - includedCount;

  return (
    <fieldset className="mt-5 rounded-xl border border-border-subtle bg-surface-canvas p-4">
      <legend className="px-2 text-xs font-bold tracking-wide text-[#7A159D] uppercase">
        People &amp; Purpose Inclusion Filter ({includedCount} included · {excludedCount} excluded)
      </legend>

      <search aria-label="Filter discovered CRM people" className="mb-3 flex flex-wrap items-center justify-between gap-2">
        <div className="flex flex-wrap items-center gap-2">
          <label htmlFor="crm-actor-search" className="visually-hidden">Search CRM people</label>
          <Input
            id="crm-actor-search"
            type="search"
            disableAutocorrect
            placeholder="Search name, email, EMP ID, or department..."
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            className="min-h-11 w-64 text-xs"
          />
          <Button type="button" onClick={() => applyPreset('all')}>Include All</Button>
          <Button type="button" onClick={() => applyPreset('matched')}>Matched Staff Only</Button>
          <Button type="button" onClick={() => applyPreset('active')}>Active Only</Button>
          <Button type="button" onClick={() => applyPreset('invert')}>Invert</Button>
          <Button type="button" onClick={() => applyPreset('none')}>Clear</Button>
        </div>

        <Button type="button" variant="primary" disabled={busy} onClick={onApplyFilter}>
          {busy ? 'Recalculating...' : 'Apply Filter & Recalculate'}
        </Button>
      </search>

      <div
        tabIndex={0}
        role="region"
        aria-labelledby="crm-roster-caption"
        className="eq-crm-table-wrapper rounded-lg border border-border-subtle bg-surface-card"
      >
        <table className="w-full text-left text-xs">
          <caption id="crm-roster-caption" className="visually-hidden">
            Discovered CRM actors with inclusion toggles and purpose reasons
          </caption>
          <thead>
            <tr className="border-b border-border-subtle bg-[#F5EDF9] text-[#39164B]">
              <th scope="col" className="px-3 py-2 font-semibold">Include</th>
              <th scope="col" className="px-3 py-2 font-semibold">CRM Person</th>
              <th scope="col" className="px-3 py-2 font-semibold">EduQuest Directory Match</th>
              <th scope="col" className="px-3 py-2 font-semibold">{metricLabel}</th>
              <th scope="col" className="px-3 py-2 font-semibold">Purpose / Filter Reason</th>
            </tr>
          </thead>
          <tbody>
            {filtered.map((actor) => {
              const checked = includedSet.has(actor.crmName.toLowerCase());
              const currentPurpose = actorPurposes[actor.crmName] ?? actor.purposeTag;
              const options = checked ? INCLUDED_PURPOSES : EXCLUDED_PURPOSES;
              return (
                <tr key={actor.crmName} className={checked ? 'border-b border-border-subtle/50' : 'border-b border-border-subtle/40 bg-surface-muted/50 opacity-80'}>
                  <td data-label="Include" className="px-3 py-2">
                    <input
                      type="checkbox"
                      aria-label={`Include ${actor.crmName}`}
                      checked={checked}
                      onChange={(e) => toggleActor(actor.crmName, e.target.checked)}
                      className="h-4 w-4 cursor-pointer accent-[#7A159D]"
                    />
                  </td>
                  <th scope="row" className="px-3 py-2 font-semibold text-text-primary">
                    {actor.crmName}
                  </th>
                  <td data-label="Directory Match" className="px-3 py-2">
                    {actor.matchedWorkEmail ? (
                      <div className="flex flex-wrap items-center gap-1.5">
                        <span className="font-mono text-[11px] font-semibold text-[#39164B]">{actor.employeeBusinessId}</span>
                        <span>{actor.matchedWorkEmail}</span>
                        {actor.departmentName ? <Badge tone="neutral">{actor.departmentName}</Badge> : null}
                        {actor.hasGoogleChatIdentity ? <Badge tone="success">Chat Ready</Badge> : null}
                      </div>
                    ) : (
                      <Badge tone="warning">Unmapped CRM Name</Badge>
                    )}
                  </td>
                  <td data-label={metricLabel} className="px-3 py-2 font-semibold">
                    {actor.metricCount}
                  </td>
                  <td data-label="Purpose" className="px-3 py-2">
                    <select
                      aria-label={`Purpose for ${actor.crmName}`}
                      value={options.includes(currentPurpose) ? currentPurpose : options[0]}
                      onChange={(e) => setPurpose(actor.crmName, e.target.value)}
                      className="min-h-9 w-full max-w-xs rounded-md border border-border-subtle bg-surface-canvas px-2 py-1 text-xs"
                    >
                      {options.map((opt) => (
                        <option key={opt} value={opt}>{opt}</option>
                      ))}
                    </select>
                  </td>
                </tr>
              );
            })}
          </tbody>
        </table>
      </div>
    </fieldset>
  );
}
