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

export interface EmployeeEditFormProps {
  readonly defaultDepartmentId?: string;
  readonly departmentOptions?: ReadonlyArray<EntityComboboxOption>;
  readonly onCreated?: (created: EmployeeCreatedDto, values: EmployeeFormValues) => void;
}

export function EmployeeEditForm({
  defaultDepartmentId = '',
  departmentOptions,
  onCreated
}: EmployeeEditFormProps) {
  const [values, setValues] = useState<EmployeeFormValues>(() => ({
    firstName: '',
    middleName: '',
    lastName: '',
    suffix: '',
    workEmail: '',
    departmentId: defaultDepartmentId,
    jobTitle: '',
    startDate: '',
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
        businessId: null,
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
      onCreated?.(created, values);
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
      aria-label="Employee details"
    >
      <p className="mb-4 text-text-muted">Employee IDs are assigned when you save.</p>
      <p className="mb-4">Full name preview <output aria-live="off"><strong>{previewName || '-'}</strong></output>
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
