'use client';

import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  setRolePermissions,
  type PermissionSummaryDto,
  type RoleSummaryDto
} from '../api/access-control.client';

export interface RolePermissionsModalProps {
  readonly role: RoleSummaryDto | null;
  readonly permissions: ReadonlyArray<PermissionSummaryDto>;
  readonly onClose: () => void;
  readonly onSaved: (roleCode: string) => Promise<void> | void;
  readonly onReloadLatest: () => Promise<void> | void;
}

export function RolePermissionsModal({
  role,
  permissions,
  onClose,
  onSaved,
  onReloadLatest
}: RolePermissionsModalProps) {
  const [selectedIds, setSelectedIds] = useState<string[]>([]);
  const [auditReason, setAuditReason] = useState('');
  const [reasonError, setReasonError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (!role) return;
    const assigned = new Set(role.permissionCodes ?? []);
    setSelectedIds(permissions.filter((p) => assigned.has(p.code)).map((p) => p.id));
    setAuditReason('');
    setReasonError(null);
    setApiError(null);
  }, [role, permissions]);

  const grouped = useMemo(() => {
    const map = new Map<string, PermissionSummaryDto[]>();
    for (const perm of permissions) {
      const bucket = map.get(perm.module) ?? [];
      bucket.push(perm);
      map.set(perm.module, bucket);
    }
    return [...map.entries()].sort(([a], [b]) => a.localeCompare(b));
  }, [permissions]);

  const togglePermission = (id: string) => {
    setSelectedIds((prev) =>
      prev.includes(id) ? prev.filter((item) => item !== id) : [...prev, id]
    );
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!role || isSubmitting) return;

    const trimmed = auditReason.trim();
    if (trimmed.length < 10) {
      setReasonError('Audit reason must be at least 10 characters.');
      return;
    }

    setReasonError(null);
    setApiError(null);
    setIsSubmitting(true);
    try {
      await setRolePermissions(role.id, {
        permissionIds: selectedIds,
        expectedRowVersion: Number(role.rowVersion ?? 1),
        auditReason: trimmed
      });
      await onSaved(role.code);
      onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to update role permissions.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={role !== null}
      title={role ? `Edit Permissions — ${role.code}` : 'Edit Role Permissions'}
      description={role ? `${role.name} (${selectedIds.length} selected)` : undefined}
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <OptimisticVersionGuard
          expectedRowVersion={Number(role?.rowVersion ?? 1)}
          hasConflict={apiError?.status === 409}
          onReloadLatest={onReloadLatest}
        />
        <div
          style={{
            maxBlockSize: '18rem',
            overflowY: 'auto',
            border: '1px solid var(--border-subtle)',
            borderRadius: '0.5rem',
            padding: '0.75rem',
            marginBlockEnd: '1rem'
          }}
        >
          {grouped.map(([mod, perms]) => (
            <fieldset key={mod} style={{ border: 0, margin: '0 0 0.75rem', padding: 0 }}>
              <legend style={{ fontWeight: 700, marginBlockEnd: '0.35rem' }}>{mod}</legend>
              <div style={{ display: 'grid', gap: '0.25rem' }}>
                {perms.map((p) => (
                  <label key={p.id} style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
                    <input
                      type="checkbox"
                      checked={selectedIds.includes(p.id)}
                      onChange={() => togglePermission(p.id)}
                    />
                    <span>
                      <code>{p.code}</code> — {p.description}
                    </span>
                  </label>
                ))}
              </div>
            </fieldset>
          ))}
        </div>
        <AccessibleField id="role-perms-reason" label="Audit Reason" hint="Minimum 10 characters" error={reasonError} required>
          {(aria) => (
            <Input
              {...aria}
              value={auditReason}
              onChange={(e) => {
                setAuditReason(e.target.value);
                if (reasonError) setReasonError(null);
              }}
            />
          )}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
          <Button type="button" disabled={isSubmitting} onClick={onClose}>
            Cancel
          </Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>
            {isSubmitting ? 'Saving...' : 'Save Permissions'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
