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
  readonly onCreated?: (created: DepartmentCreatedDto, description: string) => void;
}

export function DepartmentForm({ onCreated }: DepartmentFormProps) {
  const [name, setName] = useState('');
  const [description, setDescription] = useState('');
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const validateSingle = (field: 'name', value: string) => {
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
        businessId: null,
        name: parsed.data.name,
        description: parsed.data.description || null,
        parentDepartmentId: null
      });
      setName('');
      setDescription('');
      setFieldErrors({});
      onCreated?.(created, parsed.data.description ?? '');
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
      aria-label="Department details"
    >
      <p className="mb-4 text-text-muted">Department IDs are assigned when you save.</p>
      <UnderstandableErrorSummary error={apiError} />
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
