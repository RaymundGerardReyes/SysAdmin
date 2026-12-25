'use client';

import { useMemo, useState } from 'react';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { Input } from '@/components/ui/input';
import type { DirectoryRecipientOption } from '../api/crm-distribution.client';

export interface CrmViewerAllowlistPickerProps {
  readonly emails: readonly string[];
  readonly directoryOptions: readonly DirectoryRecipientOption[];
  readonly includedStaffEmails: readonly string[];
  readonly onChange: (nextEmails: string[]) => void;
}

const EMAIL_RE = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

export function CrmViewerAllowlistPicker({
  emails,
  directoryOptions,
  includedStaffEmails,
  onChange
}: CrmViewerAllowlistPickerProps) {
  const [comboValue, setComboValue] = useState('');
  const [manualEmail, setManualEmail] = useState('');
  const [manualError, setManualError] = useState<string | null>(null);

  const comboboxItems = useMemo<EntityComboboxOption[]>(() => {
    const selected = new Set(emails.map((e) => e.toLowerCase()));
    return directoryOptions.map((d) => ({
      value: d.email,
      label: `${d.displayName} (${d.email})`,
      code: d.code,
      subtitle: d.department || d.email,
      badge: selected.has(d.email.toLowerCase()) ? 'Added' : undefined,
      disabled: selected.has(d.email.toLowerCase()),
      searchKeywords: `${d.displayName} ${d.email} ${d.code} ${d.department}`
    }));
  }, [directoryOptions, emails]);

  const addEmail = (raw: string) => {
    const norm = raw.trim().toLowerCase();
    if (!EMAIL_RE.test(norm)) {
      setManualError('Enter a valid email address (e.g. name@eduquest.edu.ph).');
      return;
    }
    setManualError(null);
    if (!emails.some((e) => e.toLowerCase() === norm)) {
      onChange([...emails, norm]);
    }
    setManualEmail('');
  };

  const removeEmail = (target: string) => {
    onChange(emails.filter((e) => e.toLowerCase() !== target.toLowerCase()));
  };

  const addAllIncludedStaff = () => {
    const merged = new Set(emails.map((e) => e.toLowerCase()));
    for (const email of includedStaffEmails) {
      if (EMAIL_RE.test(email.trim())) merged.add(email.trim().toLowerCase());
    }
    onChange(Array.from(merged));
  };

  return (
    <fieldset className="rounded-lg border border-border-subtle bg-surface-canvas p-3">
      <legend className="px-1.5 text-xs font-bold text-text-primary">
        Authorized Viewer Emails Allowlist ({emails.length} email{emails.length === 1 ? '' : 's'})
      </legend>
      <p className="mt-0 mb-2 text-[11px] text-text-muted">
        Only the signed-in email addresses listed below can open/download email-gated links or receive 1:1 DM attachments.
      </p>

      <div className="grid grid-cols-1 gap-2 md:grid-cols-2">
        <div>
          <label htmlFor="crm-viewer-directory" className="mb-1 block text-xs font-semibold">
            Search EduQuest Staff Directory
          </label>
          <EntityCombobox
            id="crm-viewer-directory"
            name="viewerDirectory"
            value={comboValue}
            onChange={(val) => {
              if (val) addEmail(val);
              setComboValue('');
            }}
            options={comboboxItems}
            placeholder="Search employee name, EMP ID, or email..."
            emptyLabel="No matching employees found."
          />
        </div>

        <div>
          <label htmlFor="crm-viewer-manual-email" className="mb-1 block text-xs font-semibold">
            Add Workspace / External Email
          </label>
          <div className="flex gap-2">
            <Input
              id="crm-viewer-manual-email"
              type="email"
              disableAutocorrect
              placeholder="viewer@company.com"
              value={manualEmail}
              aria-invalid={manualError ? true : undefined}
              onChange={(e) => {
                setManualEmail(e.target.value);
                if (manualError) setManualError(null);
              }}
              onKeyDown={(e) => {
                if (e.key === 'Enter' && !e.nativeEvent.isComposing) {
                  e.preventDefault();
                  addEmail(manualEmail);
                }
              }}
            />
            <Button type="button" onClick={() => addEmail(manualEmail)}>Add</Button>
          </div>
          {manualError ? <span role="alert" className="mt-1 block text-xs font-semibold text-status-danger">{manualError}</span> : null}
        </div>
      </div>

      {includedStaffEmails.length > 0 ? (
        <div className="mt-2.5">
          <Button type="button" onClick={addAllIncludedStaff}>
            + Add All Included Report Staff Emails ({includedStaffEmails.length})
          </Button>
        </div>
      ) : null}

      <div className="mt-2.5 flex flex-wrap gap-1.5" aria-live="polite">
        {emails.length === 0 ? (
          <span className="text-xs text-text-muted">No viewer emails added yet.</span>
        ) : (
          emails.map((email) => (
            <Badge key={email} tone="accent" className="gap-1.5 py-1">
              <span>{email}</span>
              <button
                type="button"
                aria-label={`Remove ${email}`}
                onClick={() => removeEmail(email)}
                className="ml-1 cursor-pointer border-0 bg-transparent p-0 text-xs font-bold text-current"
              >
                ×
              </button>
            </Badge>
          ))
        )}
      </div>
    </fieldset>
  );
}
