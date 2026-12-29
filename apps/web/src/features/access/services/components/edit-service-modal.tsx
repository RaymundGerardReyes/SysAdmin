'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { updateService, type ServiceDto, type ServiceStatus } from '../api/services.client';
import { buildServiceCategoryOptions } from '../service-categories';

const SERVICE_STATUS_TO_CODE: Record<string, '1' | '2' | '3' | '4'> = {
  Active: '1',
  Paused: '2',
  Deprecated: '3',
  Retired: '4'
};

export interface EditServiceModalProps {
  readonly open: boolean;
  readonly service: ServiceDto;
  readonly onClose: () => void;
  readonly onUpdated: (next: ServiceDto) => void;
}

export function EditServiceModal({ open, service, onClose, onUpdated }: EditServiceModalProps) {
  const [name, setName] = useState(service.name);
  const [category, setCategory] = useState(service.category);
  const [providerVendor, setProviderVendor] = useState(service.providerVendor ?? '');
  const [portalUrl, setPortalUrl] = useState(service.portalUrl ?? '');
  const [statusCode, setStatusCode] = useState<'1' | '2' | '3' | '4'>(
    SERVICE_STATUS_TO_CODE[service.status] ?? '1'
  );
  const [notes, setNotes] = useState(service.notes ?? '');
  const [validationError, setValidationError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const rowVersion = Number(service.rowVersion ?? 1);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;
    if (name.trim().length < 2 || category.trim().length < 2) {
      setValidationError('Service name and category must each be at least 2 characters.');
      return;
    }

    setValidationError(null);
    setApiError(null);
    setIsSubmitting(true);
    try {
      const updated = await updateService(service.id, {
        name: name.trim(),
        category: category.trim(),
        providerVendor: providerVendor.trim() || null,
        portalUrl: portalUrl.trim() || null,
        status: Number(statusCode) as ServiceStatus,
        notes: notes.trim() || null,
        expectedRowVersion: rowVersion
      });
      onUpdated({
        ...service,
        name: updated.name,
        category: category.trim(),
        providerVendor: providerVendor.trim() || null,
        portalUrl: portalUrl.trim() || null,
        status: updated.status,
        notes: notes.trim() || null,
        rowVersion: Number(updated.rowVersion ?? rowVersion + 1)
      });
      onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to update service.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={open}
      title={`Edit Service — ${service.businessId}`}
      description="Updates service catalog metadata and lifecycle state."
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <OptimisticVersionGuard
          expectedRowVersion={rowVersion}
          hasConflict={Boolean(apiError?.isConcurrencyConflict)}
        />
        <AccessibleField id="svc-edit-name" label="Service Name" error={validationError} required>
          {(aria) => <Input {...aria} value={name} onChange={(e) => setName(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="svc-edit-category" label="Category" required>
          {(aria) => (
            <Select
              {...aria}
              value={category}
              onChange={(e) => setCategory(e.target.value)}
              options={buildServiceCategoryOptions(service.category)}
            />
          )}
        </AccessibleField>
        <AccessibleField id="svc-edit-vendor" label="Provider Vendor">
          {(aria) => <Input {...aria} value={providerVendor} onChange={(e) => setProviderVendor(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="svc-edit-url" label="Admin Portal URL">
          {(aria) => <Input {...aria} type="url" value={portalUrl} onChange={(e) => setPortalUrl(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="svc-edit-status" label="Service Status" required>
          {(aria) => (
            <Select
              {...aria}
              value={statusCode}
              onChange={(e) => setStatusCode(e.target.value as '1' | '2' | '3' | '4')}
              options={[
                { value: '1', label: 'Active (1)' },
                { value: '2', label: 'Paused (2)' },
                { value: '3', label: 'Deprecated (3)' },
                { value: '4', label: 'Retired (4)' }
              ]}
            />
          )}
        </AccessibleField>
        <AccessibleField id="svc-edit-notes" label="Notes">
          {(aria) => <Input {...aria} value={notes} onChange={(e) => setNotes(e.target.value)} />}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
          <Button type="button" disabled={isSubmitting} onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>
            {isSubmitting ? 'Saving...' : 'Save Service'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
