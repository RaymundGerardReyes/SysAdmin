'use client';

import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import type { CrmSpaceViewerAlignment } from '../api/crm-distribution.types';
import type { CrmBinaryFormat, CrmDeliveryVisibilityMode } from '../api/crm-intelligence.types';

export interface CrmVisibilityPolicyFieldsetProps {
  readonly formats: readonly CrmBinaryFormat[];
  readonly onToggleFormat: (fmt: CrmBinaryFormat) => void;
  readonly visibilityMode: CrmDeliveryVisibilityMode;
  readonly onChangeMode: (mode: CrmDeliveryVisibilityMode) => void;
  readonly selfScopeDm: boolean;
  readonly onChangeSelfScopeDm: (checked: boolean) => void;
  readonly targetSpace: string;
  readonly onChangeTargetSpace: (spaceName: string) => void;
  readonly spaceOptions: readonly EntityComboboxOption[];
  readonly alignment: CrmSpaceViewerAlignment | null;
  readonly onCheckAlignment: () => void;
}

export function CrmVisibilityPolicyFieldset({
  formats,
  onToggleFormat,
  visibilityMode,
  onChangeMode,
  selfScopeDm,
  onChangeSelfScopeDm,
  targetSpace,
  onChangeTargetSpace,
  spaceOptions,
  alignment,
  onCheckAlignment
}: CrmVisibilityPolicyFieldsetProps) {
  return (
    <fieldset className="rounded-lg border border-border-subtle p-3">
      <legend className="px-1 text-xs font-bold">Output Formats &amp; Email View-Control Policy</legend>
      <div className="mb-3 flex flex-wrap gap-3 text-xs">
        {([['xlsx', 'Branded Excel (.xlsx)'], ['csv', 'Normalized CSV (.csv)'], ['pdf', 'Readable A3 PDF (.pdf)']] as const).map(([fmt, label]) => (
          <label key={fmt} className="inline-flex cursor-pointer items-center gap-1.5 font-semibold">
            <input type="checkbox" checked={formats.includes(fmt)} onChange={() => onToggleFormat(fmt)} className="accent-[#7A159D]" />
            {label}
          </label>
        ))}
      </div>

      <div className="grid grid-cols-1 gap-2 text-xs md:grid-cols-3">
        {([
          ['RestrictedPortalVaultLink', 'Email-Gated Portal Link (Recommended)', 'Posts Space card; only allowlisted emails can view/download.'],
          ['DirectMessagePerAuthorizedEmail', 'Private 1:1 DMs to Authorized Emails', 'Uploads native file attachments directly into each viewer DM.'],
          ['DirectSpaceAttachmentWithMembershipAudit', 'Direct Space Attachment + Audit', 'Uploads native file into Space with membership mismatch check.']
        ] as const).map(([mode, heading, desc]) => (
          <label key={mode} className="flex cursor-pointer flex-col gap-1 rounded-lg border border-border-subtle bg-surface-canvas p-2.5">
            <span className="flex items-center gap-1.5 font-bold">
              <input type="radio" name="crm-vis-mode" checked={visibilityMode === mode} onChange={() => onChangeMode(mode)} className="accent-[#7A159D]" />
              {heading}
            </span>
            <span className="text-[11px] text-text-muted">{desc}</span>
          </label>
        ))}
      </div>

      {visibilityMode === 'DirectMessagePerAuthorizedEmail' ? (
        <label className="mt-2 inline-flex cursor-pointer items-center gap-2 text-xs">
          <input type="checkbox" checked={selfScopeDm} onChange={(e) => onChangeSelfScopeDm(e.target.checked)} className="accent-[#7A159D]" />
          Prefer self-scoped recipient metadata on private 1:1 DM dispatches
        </label>
      ) : (
        <div className="mt-3 flex flex-wrap items-end gap-2">
          <div className="min-w-64 flex-1">
            <label htmlFor="crm-target-space" className="mb-1 block text-xs font-semibold">Target Google Chat Space</label>
            <EntityCombobox
              id="crm-target-space"
              name="targetSpace"
              value={targetSpace}
              onChange={onChangeTargetSpace}
              options={spaceOptions}
              placeholder="Select Google Chat space..."
              emptyLabel="No Google Chat spaces loaded."
            />
          </div>
          {visibilityMode === 'DirectSpaceAttachmentWithMembershipAudit' && targetSpace ? (
            <Button type="button" onClick={onCheckAlignment}>Verify Space Members</Button>
          ) : null}
        </div>
      )}

      {alignment ? (
        <div className="mt-2">
          <AlertBanner
            tone={alignment.unlistedMembers.length > 0 ? 'warning' : 'success'}
            title={alignment.unlistedMembers.length > 0
              ? `${alignment.unlistedMembers.length} Space member(s) are outside your Viewer Allowlist`
              : `All ${alignment.totalHumanMembers} Space member(s) match your Viewer Allowlist`}
          >
            {alignment.unlistedMembers.length > 0 ? `Unlisted members: ${alignment.unlistedMembers.join(', ')}` : undefined}
          </AlertBanner>
        </div>
      ) : null}
    </fieldset>
  );
}
