'use client';

import { useState, type FormEvent } from 'react';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import type { EntityComboboxOption } from '@/components/ui/entity-combobox';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { createEmployee, type EmployeeCreatedDto } from '../api/employees.client';
import { createEmployeeSchema, derivePreviewFullName } from '../schemas/employee-form.schema';
import { EmployeeFormFields, type EmployeeFormValues } from './employee-form-fields';

function getTodayIsoDate(): string {
  return new Date().toISOString().slice(0, 10);
}

export interface EmployeeEditFormProps {
  readonly defaultDepartmentId?: string;
  readonly departmentOptions?: ReadonlyArray<EntityComboboxOption>;
  readonly onCreated?: (created: EmployeeCreatedDto) => void;
}

export function EmployeeEditForm({
  defaultDepartmentId = '',
  departmentOptions,
  onCreated
}: EmployeeEditFormProps) {
  const [values, setValues] = useState<EmployeeFormValues>(() => ({
    businessId: '',
    firstName: '',
    middleName: '',
    lastName: '',
    suffix: '',
    workEmail: '',
    departmentId: defaultDepartmentId,
    jobTitle: '',
    startDate: getTodayIsoDate(),
    endDate: ''
  }));
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const previewName = derivePreviewFullName(values);

  const handleFieldChange = (field: keyof EmployeeFormValues, value: string) => {
    setValues((prev) => ({ ...prev, [field]: value }));
    if (errors[field]) setErrors((prev) => ({ ...prev, [field]: '' }));
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;
    setApiError(null);

    const parsed = createEmployeeSchema.safeParse(values);
    if (!parsed.success) {
      const next: Record<string, string> = {};
      for (const issue of parsed.error.issues) {
        const key = String(issue.path[0] ?? 'form');
        if (!next[key]) next[key] = issue.message;
      }
      setErrors(next);
      return;
    }

    setIsSubmitting(true);
    try {
      const created = await createEmployee({
        businessId: parsed.data.businessId,
        firstName: parsed.data.firstName,
        middleName: parsed.data.middleName || null,
        lastName: parsed.data.lastName,
        suffix: parsed.data.suffix || null,
        workEmail: parsed.data.workEmail,
        departmentId: parsed.data.departmentId,
        jobTitle: parsed.data.jobTitle,
        startDate: parsed.data.startDate,
        endDate: parsed.data.endDate || null
      });
      setErrors({});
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
      aria-labelledby="emp-form-heading"
      style={{
        background: 'var(--surface-card)',
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.75rem',
        padding: '1.25rem',
        marginBlockEnd: '1.5rem'
      }}
    >
      <h2 id="emp-form-heading" style={{ margin: '0 0 0.5rem', fontSize: '1.125rem' }}>
        Onboard Employee Master Record
      </h2>
      <p style={{ margin: '0 0 1rem', fontSize: '0.875rem', color: 'var(--text-muted)' }}>
        Server-derived Full Name Preview: <output aria-live="off"><strong>{previewName || '-'}</strong></output>
      </p>

      <UnderstandableErrorSummary error={apiError} />

      <EmployeeFormFields
        values={values}
        errors={errors}
        departmentOptions={departmentOptions}
        onChange={handleFieldChange}
      />

      <Button type="submit" variant="primary" disabled={isSubmitting}>
        {isSubmitting ? 'Saving Employee...' : 'Save Employee Record'}
      </Button>
    </form>
  );
}
