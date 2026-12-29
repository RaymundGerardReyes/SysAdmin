'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { Dialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { createService, type ServiceDto } from '../api/services.client';
import { buildServiceCategoryOptions, suggestServiceCategory } from '../service-categories';

const CATEGORY_OPTIONS = [{ value: '', label: 'Choose a category' }, ...buildServiceCategoryOptions()];

export interface CreateServiceDialogProps {
  readonly onClose: () => void;
  readonly onCreated: (service: ServiceDto) => void;
}

export function CreateServiceDialog({ onClose, onCreated }: CreateServiceDialogProps) {
  const [name, setName] = useState('');
  const [chosenCategory, setChosenCategory] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const suggestion = suggestServiceCategory(name);
  // A category the admin picked always wins over the suggestion.
  const category = chosenCategory ?? suggestion ?? '';

  const handleCreate = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;
    setApiError(null);
    setIsSubmitting(true);
    try {
      const created = await createService({
        businessId: null,
        name: name.trim(),
        category,
        providerVendor: null,
        portalUrl: null,
        notes: null
      });
      onCreated({
        id: created.id,
        businessId: created.businessId,
        name: created.name,
        category,
        providerVendor: null,
        portalUrl: null,
        status: created.status,
        notes: null,
        rowVersion: created.rowVersion,
        createdByActorId: created.createdByActorId,
        createdByDisplayName: created.createdByDisplayName,
        createdAtUtc: created.createdAtUtc
      });
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Could not register the service. Check your connection and try again.' }, 0)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Dialog open title="Add service" onClose={onClose}>
      <form onSubmit={handleCreate}>
        <UnderstandableErrorSummary error={apiError} />
        <div className="grid grid-cols-[repeat(auto-fit,minmax(13rem,1fr))] items-start gap-x-4">
          <AccessibleField id="svc-name" label="Service Name" hint="Such as ChatGPT or Zoom." required>
            {(p) => <Input {...p} name="name" value={name} onChange={(e) => setName(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField
            id="svc-cat"
            label="Category"
            hint={
              chosenCategory === null && suggestion
                ? 'Suggested from the name.'
                : 'The kind of service it is.'
            }
            required
          >
            {(p) => (
              <Select
                {...p}
                name="category"
                value={category}
                options={CATEGORY_OPTIONS}
                onChange={(e) => setChosenCategory(e.target.value || null)}
              />
            )}
          </AccessibleField>
        </div>
        <Button type="submit" variant="primary" disabled={isSubmitting}>
          {isSubmitting ? 'Registering...' : 'Register Service'}
        </Button>
        <Button className="ml-3" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </form>
    </Dialog>
  );
}
