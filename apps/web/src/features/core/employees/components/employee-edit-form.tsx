'use client';

import { useState, type FormEvent } from 'react';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { createEmployee, type EmployeeCreatedDto } from '../api/employees.client';
import { createEmployeeSchema, derivePreviewFullName } from '../schemas/employee-form.schema';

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
  const [businessId, setBusinessId] = useState('');
  const [firstName, setFirstName] = useState('');
  const [middleName, setMiddleName] = useState('');
  const [lastName, setLastName] = useState('');
  const [suffix, setSuffix] = useState('');
  const [workEmail, setWorkEmail] = useState('');
  const [departmentId, setDepartmentId] = useState(defaultDepartmentId);
  const [jobTitle, setJobTitle] = useState('');
  const [startDate, setStartDate] = useState(getTodayIsoDate);
  const [endDate, setEndDate] = useState('');
  const [errors, setErrors] = useState<Record<string, string>>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const previewName = derivePreviewFullName({ firstName, middleName, lastName, suffix });

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;
    setApiError(null);

    const parsed = createEmployeeSchema.safeParse({
      businessId,
      firstName,
      middleName,
      lastName,
      suffix,
      workEmail,
      departmentId,
      jobTitle,
      startDate,
      endDate
    });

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

      <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(14rem, 1fr))', gap: '0 1rem' }}>
        <AccessibleField id="emp-business-id" label="Employee ID" hint="Format: EMP-1001" error={errors.businessId} required>
          {(p) => (
            <Input
              {...p}
              name="businessId"
              disableAutocorrect
              value={businessId}
              onChange={(e) => {
                setBusinessId(e.target.value);
                if (errors.businessId) setErrors((prev) => ({ ...prev, businessId: '' }));
              }}
              required
            />
          )}
        </AccessibleField>

        <AccessibleField id="emp-email" label="Work Email" error={errors.workEmail} required>
          {(p) => (
            <Input
              {...p}
              name="workEmail"
              type="email"
              autoComplete="email"
              disableAutocorrect
              value={workEmail}
              onChange={(e) => {
                setWorkEmail(e.target.value);
                if (errors.workEmail) setErrors((prev) => ({ ...prev, workEmail: '' }));
              }}
              required
            />
          )}
        </AccessibleField>

        <AccessibleField id="emp-first-name" label="First Name" error={errors.firstName} required>
          {(p) => (
            <Input
              {...p}
              name="firstName"
              value={firstName}
              onChange={(e) => {
                setFirstName(e.target.value);
                if (errors.firstName) setErrors((prev) => ({ ...prev, firstName: '' }));
              }}
              required
            />
          )}
        </AccessibleField>

        <AccessibleField id="emp-middle-name" label="Middle Name">
          {(p) => <Input {...p} name="middleName" value={middleName} onChange={(e) => setMiddleName(e.target.value)} />}
        </AccessibleField>

        <AccessibleField id="emp-last-name" label="Last Name" error={errors.lastName} required>
          {(p) => (
            <Input
              {...p}
              name="lastName"
              value={lastName}
              onChange={(e) => {
                setLastName(e.target.value);
                if (errors.lastName) setErrors((prev) => ({ ...prev, lastName: '' }));
              }}
              required
            />
          )}
        </AccessibleField>

        <AccessibleField id="emp-suffix" label="Suffix">
          {(p) => <Input {...p} name="suffix" value={suffix} onChange={(e) => setSuffix(e.target.value)} />}
        </AccessibleField>

        <AccessibleField
          id="emp-dept-id"
          label={departmentOptions ? 'Department' : 'Department UUID'}
          error={errors.departmentId}
          required
        >
          {(p) =>
            departmentOptions ? (
              <EntityCombobox
                id={p.id}
                name="departmentId"
                value={departmentId}
                options={departmentOptions}
                placeholder="Search department..."
                aria-describedby={p['aria-describedby']}
                aria-invalid={p['aria-invalid'] ? true : undefined}
                required
                onChange={(val) => {
                  setDepartmentId(val);
                  if (errors.departmentId) setErrors((prev) => ({ ...prev, departmentId: '' }));
                }}
              />
            ) : (
              <Input
                {...p}
                name="departmentId"
                disableAutocorrect
                value={departmentId}
                onChange={(e) => {
                  setDepartmentId(e.target.value);
                  if (errors.departmentId) setErrors((prev) => ({ ...prev, departmentId: '' }));
                }}
                required
              />
            )
          }
        </AccessibleField>

        <AccessibleField id="emp-job-title" label="Job Title" error={errors.jobTitle} required>
          {(p) => (
            <Input
              {...p}
              name="jobTitle"
              value={jobTitle}
              onChange={(e) => {
                setJobTitle(e.target.value);
                if (errors.jobTitle) setErrors((prev) => ({ ...prev, jobTitle: '' }));
              }}
              required
            />
          )}
        </AccessibleField>

        <AccessibleField id="emp-start-date" label="Start Date (YYYY-MM-DD)" error={errors.startDate} required>
          {(p) => (
            <Input {...p} name="startDate" value={startDate} onChange={(e) => setStartDate(e.target.value)} required />
          )}
        </AccessibleField>

        <AccessibleField id="emp-end-date" label="End Date (Optional)" error={errors.endDate}>
          {(p) => (
            <Input
              {...p}
              name="endDate"
              value={endDate}
              onChange={(e) => {
                setEndDate(e.target.value);
                if (errors.endDate) setErrors((prev) => ({ ...prev, endDate: '' }));
              }}
            />
          )}
        </AccessibleField>
      </div>

      <Button type="submit" variant="primary" disabled={isSubmitting}>
        {isSubmitting ? 'Saving Employee...' : 'Save Employee Record'}
      </Button>
    </form>
  );
}
