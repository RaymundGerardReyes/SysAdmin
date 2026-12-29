'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import type { RoleSummaryDto } from '../../access-control/api/access-control.client';

const MIN_REASON_LENGTH = 10;

export interface UserRolesPanelProps {
  readonly email: string;
  readonly assignedRoles: ReadonlyArray<RoleSummaryDto>;
  readonly availableRoles: ReadonlyArray<RoleSummaryDto>;
  readonly busy: boolean;
  /** Both resolve to true when the change was saved. */
  readonly onAssign: (role: RoleSummaryDto) => Promise<boolean>;
  readonly onRemove: (role: RoleSummaryDto, reason: string) => Promise<boolean>;
}

export function UserRolesPanel({ email, assignedRoles, availableRoles, busy, onAssign, onRemove }: UserRolesPanelProps) {
  const [roleToAssign, setRoleToAssign] = useState('');
  const [acknowledged, setAcknowledged] = useState(false);
  const [removingId, setRemovingId] = useState<string | null>(null);
  const [reason, setReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const selected = availableRoles.find((role) => role.id === roleToAssign);

  const stopRemoving = () => {
    setRemovingId(null);
    setReason('');
    setReasonError(null);
  };

  const handleAssign = async () => {
    if (!selected || !acknowledged || busy) return;
    if (await onAssign(selected)) {
      setRoleToAssign('');
      setAcknowledged(false);
    }
  };

  const handleRemove = async (event: FormEvent, role: RoleSummaryDto) => {
    event.preventDefault();
    if (busy) return;
    if (reason.trim().length < MIN_REASON_LENGTH) {
      setReasonError(`Write at least ${MIN_REASON_LENGTH} characters so others can understand this change later.`);
      return;
    }
    if (await onRemove(role, reason.trim())) stopRemoving();
  };

  return (
    <section aria-labelledby="drawer-roles-heading" className="grid gap-3">
      <div>
        <h3 id="drawer-roles-heading" className="font-semibold">Roles</h3>
        <p className="mt-1 text-sm text-text-muted">A role decides what this person can see and do in EduQuest.</p>
      </div>
      {assignedRoles.length === 0 ? (
        <p className="text-sm">No roles yet. Without a role, most pages stay hidden.</p>
      ) : (
        <ul className="grid list-none gap-2 p-0">
          {assignedRoles.map((role) => (
            <li key={role.id} className="rounded-lg border border-border-subtle p-3">
              <div className="flex items-center justify-between gap-2">
                <strong className="text-sm">{role.name}</strong>
                {removingId !== role.id && (
                  <Button type="button" disabled={busy} aria-label={`Remove role ${role.name}`} onClick={() => {
                    stopRemoving();
                    setRemovingId(role.id);
                  }}>Remove</Button>
                )}
              </div>
              {removingId === role.id && (
                <form className="mt-3" noValidate onSubmit={(e) => void handleRemove(e, role)}>
                  <AccessibleField id="drawer-revoke-reason" label="Why are you removing this role?" error={reasonError} required
                    hint="Saved in the change history.">
                    {(aria) => <Input {...aria} value={reason} onChange={(e) => setReason(e.target.value)} />}
                  </AccessibleField>
                  <div className="flex justify-end gap-2">
                    <Button type="button" disabled={busy} onClick={stopRemoving}>Keep role</Button>
                    <Button type="submit" variant="danger" disabled={busy}>Remove role</Button>
                  </div>
                </form>
              )}
            </li>
          ))}
        </ul>
      )}
      {availableRoles.length > 0 && (
        <div>
          <AccessibleField id="drawer-assign-role" label="Add a role">
            {(aria) => (
              <Select {...aria} value={roleToAssign} disabled={busy}
                onChange={(e) => {
                  setAcknowledged(false);
                  setRoleToAssign(e.target.value);
                }}
                options={[{ value: '', label: 'Choose a role...' }, ...availableRoles.map((r) => ({ value: r.id, label: r.name }))]} />
            )}
          </AccessibleField>
          {selected && (
            <div className="grid gap-3">
              <label className="flex items-start gap-2 text-sm">
                <input type="checkbox" className="mt-1" checked={acknowledged} disabled={busy}
                  onChange={(e) => setAcknowledged(e.target.checked)} />
                I understand {email} gets {selected.name} access immediately.
              </label>
              <Button type="button" variant="primary" disabled={busy || !acknowledged} onClick={() => void handleAssign()}>
                Add role
              </Button>
            </div>
          )}
        </div>
      )}
    </section>
  );
}
