'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { createDepartment, type DepartmentCreatedDto } from '../api/departments.client';
import { createDepartmentSchema } from '../schemas/department-form.schema';

export interface DepartmentFormProps {
  readonly onCreated?: (created: DepartmentCreatedDto) => void;
}

export function DepartmentForm({ onCreated }: DepartmentFormProps) {
  const [businessId, setBusinessId] = useState('');
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const validateSingle = (field: 'businessId' | 'name', value: string) => {
    const partial = createDepartmentSchema.shape[field].safeParse(value);
    setFieldErrors((prev) => ({
      ...prev,
      [field]: partial.success ? '' : (partial.error.issues[0]?.message ?? 'Invalid value')
    }));
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;
    setApiError(null);

    const parsed = createDepartmentSchema.safeParse({
      businessId,
      name,
      description,
      parentDepartmentId: ''
    });

    if (!parsed.success) {
      const nextErrors: Record<string, string> = {};
      for (const issue of parsed.error.issues) {
        const key = String(issue.path[0] ?? 'form');
        if (!nextErrors[key]) nextErrors[key] = issue.message;
      }
      setFieldErrors(nextErrors);
      return;
    }

    setIsSubmitting(true);
    try {
      const created = await createDepartment({
        businessId: parsed.data.businessId,
        name: parsed.data.name,
        description: parsed.data.description || null,
        parentDepartmentId: null
      });
      setBusinessId('');
      setName('');
      setDescription('');
      setFieldErrors({});
      onCreated?.(created);
    } catch (err) {
      if (err instanceof ApiClientError) {
        setApiError(err.translated);
      } else {
        setApiError(
          translateProblemDetails(
            { detail: err instanceof Error ? err.message : 'Unexpected network error. Please retry.' },
            500
          )
        );
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <form
      onSubmit={handleSubmit}
      noValidate
      aria-labelledby="create-dept-heading"
      style={{
        background: 'var(--surface-card)',
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.75rem',
        padding: '1.25rem',
        marginBlockEnd: '1.5rem'
      }}
    >
      <h2 id="create-dept-heading" style={{ margin: '0 0 1rem', fontSize: '1.125rem' }}>
        Register Department
      </h2>
      <UnderstandableErrorSummary error={apiError} />

      <AccessibleField
        id="dept-business-id"
        label="Department Business ID"
        hint="Canonical code format: DEPT-ENG01"
        error={fieldErrors.businessId || null}
        required
      >
        {(ariaProps) => (
          <Input
            {...ariaProps}
            name="businessId"
            disableAutocorrect
            value={businessId}
            onBlur={() => {
              if (businessId) validateSingle('businessId', businessId);
            }}
            onChange={(e) => {
              setBusinessId(e.target.value);
              if (fieldErrors.businessId) setFieldErrors((prev) => ({ ...prev, businessId: '' }));
            }}
            required
          />
        )}
      </AccessibleField>

      <AccessibleField
        id="dept-name"
        label="Department Name"
        error={fieldErrors.name || null}
        required
      >
        {(ariaProps) => (
          <Input
            {...ariaProps}
            name="name"
            value={name}
            onBlur={() => {
              if (name) validateSingle('name', name);
            }}
            onChange={(e) => {
              setName(e.target.value);
              if (fieldErrors.name) setFieldErrors((prev) => ({ ...prev, name: '' }));
            }}
            required
          />
        )}
      </AccessibleField>

      <AccessibleField id="dept-description" label="Description">
        {(ariaProps) => (
          <Input
            {...ariaProps}
            name="description"
            value={description}
            onChange={(e) => setDescription(e.target.value)}
          />
        )}
      </AccessibleField>

      <Button type="submit" variant="primary" disabled={isSubmitting}>
        {isSubmitting ? 'Saving Department...' : 'Create Department'}
      </Button>
    </form>
  );
}
