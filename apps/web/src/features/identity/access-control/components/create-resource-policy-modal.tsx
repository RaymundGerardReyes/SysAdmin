'use client';

import { useMemo, useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import type { ApplicationUserSummaryDto } from '../../users/api/users.client';
import { createResourcePolicy, type PolicyEffect } from '../api/access-control.client';

export interface CreateResourcePolicyModalProps {
  readonly open: boolean;
  readonly users: ReadonlyArray<ApplicationUserSummaryDto>;
  readonly onClose: () => void;
  readonly onCreated: () => Promise<void> | void;
}

export function CreateResourcePolicyModal({
  open,
  users,
  onClose,
  onCreated
}: CreateResourcePolicyModalProps) {
  const [applicationUserId, setApplicationUserId] = useState('');
  const [effect, setEffect] = useState<'1' | '2'>('2');
  const [operationCode, setOperationCode] = useState('*');
  const [resourceType, setResourceType] = useState('*');
  const [resourceIdPattern, setResourceIdPattern] = useState('*');
  const [auditReason, setAuditReason] = useState('');
  const [validationError, setValidationError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const userOptions = useMemo<ReadonlyArray<EntityComboboxOption>>(
    () =>
      users.map((u) => ({
        value: u.id,
        label: u.displayName,
        code: u.businessId,
        subtitle: u.email,
        badge: u.status
      })),
    [users]
  );

  const resetAndClose = () => {
    setApplicationUserId('');
    setEffect('2');
    setOperationCode('*');
    setResourceType('*');
    setResourceIdPattern('*');
    setAuditReason('');
    setValidationError(null);
    setApiError(null);
    onClose();
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;

    const reason = auditReason.trim();
    if (!applicationUserId.trim()) {
      setValidationError('Select a target application user.');
      return;
    }
    if (!operationCode.trim() || !resourceType.trim() || !resourceIdPattern.trim()) {
      setValidationError('Operation code, resource type, and resource ID pattern are required.');
      return;
    }
    if (reason.length < 10) {
      setValidationError('Audit reason must be at least 10 characters.');
      return;
    }

    setValidationError(null);
    setApiError(null);
    setIsSubmitting(true);
    try {
      await createResourcePolicy({
        applicationUserId: applicationUserId.trim(),
        operationCode: operationCode.trim(),
        resourceType: resourceType.trim(),
        resourceIdPattern: resourceIdPattern.trim(),
        effect: Number(effect) as PolicyEffect,
        auditReason: reason
      });
      await onCreated();
      resetAndClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to create resource policy.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={open}
      title="Create Scoped ABAC Resource Policy"
      description="Explicit Deny (2) always overrides Allow (1) and RBAC role grants."
      onClose={() => {
        if (!isSubmitting) resetAndClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <AccessibleField id="abac-user" label="Target Application User" error={validationError} required>
          {(aria) => (
            <EntityCombobox
              id={aria.id}
              name="applicationUserId"
              value={applicationUserId}
              onChange={setApplicationUserId}
              options={userOptions}
              placeholder="Search user by ID, name, or email..."
              aria-describedby={aria['aria-describedby']}
              required
            />
          )}
        </AccessibleField>
        <AccessibleField id="abac-effect" label="Policy Effect" required>
          {(aria) => (
            <Select
              {...aria}
              value={effect}
              onChange={(e) => setEffect(e.target.value === '1' ? '1' : '2')}
              options={[
                { value: '1', label: 'Allow (1)' },
                { value: '2', label: 'Deny (2 — overrides Allow)' }
              ]}
            />
          )}
        </AccessibleField>
        <AccessibleField id="abac-op" label="Operation Code" hint="Use '*' or exact permission code" required>
          {(aria) => (
            <Input {...aria} isCodeOrIdentifier value={operationCode} onChange={(e) => setOperationCode(e.target.value)} />
          )}
        </AccessibleField>
        <AccessibleField id="abac-type" label="Resource Type" hint="Example: *, Department, Employee, Service, Subscription" required>
          {(aria) => (
            <Input {...aria} isCodeOrIdentifier value={resourceType} onChange={(e) => setResourceType(e.target.value)} />
          )}
        </AccessibleField>
        <AccessibleField id="abac-pattern" label="Resource ID Pattern" hint="Use '*' or target UUID/pattern" required>
          {(aria) => (
            <Input {...aria} isCodeOrIdentifier value={resourceIdPattern} onChange={(e) => setResourceIdPattern(e.target.value)} />
          )}
        </AccessibleField>
        <AccessibleField id="abac-reason" label="Audit Reason" hint="Minimum 10 characters" required>
          {(aria) => <Input {...aria} value={auditReason} onChange={(e) => setAuditReason(e.target.value)} />}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
          <Button type="button" disabled={isSubmitting} onClick={resetAndClose}>
            Cancel
          </Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>
            {isSubmitting ? 'Creating...' : 'Create Policy'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
