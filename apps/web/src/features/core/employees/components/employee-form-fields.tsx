'use client';

import { AccessibleField } from '@/components/forms/accessible-field';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { Input } from '@/components/ui/input';

export interface EmployeeFormValues {
  readonly firstName: string;
  readonly middleName: string;
  readonly lastName: string;
  readonly suffix: string;
  readonly workEmail: string;
  readonly departmentId: string;
  readonly jobTitle: string;
  readonly startDate: string;
  readonly endDate: string;
}

export interface EmployeeFormFieldsProps {
  readonly values: EmployeeFormValues;
  readonly errors: Readonly<Record<string, string>>;
  readonly departmentOptions?: ReadonlyArray<EntityComboboxOption>;
  readonly onChange: (field: keyof EmployeeFormValues, value: string) => void;
}

export function EmployeeFormFields({
  values,
  errors,
  departmentOptions,
  onChange
}: EmployeeFormFieldsProps) {
  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(min(100%, 14rem), 1fr))', gap: '0 1rem' }}>
      <AccessibleField id="emp-email" label="Work Email" error={errors.workEmail} required>
        {(p) => (
          <Input
            {...p}
            name="workEmail"
            type="email"
            autoComplete="email"
            disableAutocorrect
            value={values.workEmail}
            onChange={(e) => onChange('workEmail', e.target.value)}
            required
          />
        )}
      </AccessibleField>

      <AccessibleField id="emp-first-name" label="First Name" error={errors.firstName} required>
        {(p) => (
          <Input
            {...p}
            name="firstName"
            value={values.firstName}
            onChange={(e) => onChange('firstName', e.target.value)}
            required
          />
        )}
      </AccessibleField>

      <AccessibleField id="emp-middle-name" label="Middle Name">
        {(p) => (
          <Input
            {...p}
            name="middleName"
            value={values.middleName}
            onChange={(e) => onChange('middleName', e.target.value)}
          />
        )}
      </AccessibleField>

      <AccessibleField id="emp-last-name" label="Last Name" error={errors.lastName} required>
        {(p) => (
          <Input
            {...p}
            name="lastName"
            value={values.lastName}
            onChange={(e) => onChange('lastName', e.target.value)}
            required
          />
        )}
      </AccessibleField>

      <AccessibleField id="emp-suffix" label="Suffix">
        {(p) => (
          <Input
            {...p}
            name="suffix"
            value={values.suffix}
            onChange={(e) => onChange('suffix', e.target.value)}
          />
        )}
      </AccessibleField>

      <AccessibleField
        id="emp-dept-id"
        label="Department"
        error={errors.departmentId}
        required
      >
        {(p) =>
          (
            <EntityCombobox
              id={p.id}
              name="departmentId"
              value={values.departmentId}
              options={departmentOptions ?? []}
              placeholder="Search department..."
              aria-describedby={p['aria-describedby']}
              aria-invalid={p['aria-invalid'] ? true : undefined}
              required
              onChange={(val) => onChange('departmentId', val)}
            />
          )
        }
      </AccessibleField>

      <AccessibleField id="emp-job-title" label="Job Title" error={errors.jobTitle} required>
        {(p) => (
          <Input
            {...p}
            name="jobTitle"
            value={values.jobTitle}
            onChange={(e) => onChange('jobTitle', e.target.value)}
            required
          />
        )}
      </AccessibleField>

      <AccessibleField id="emp-start-date" label="Start Date (YYYY-MM-DD)" error={errors.startDate} required>
        {(p) => (
          <Input
            {...p}
            type="date" name="startDate"
            value={values.startDate}
            onChange={(e) => onChange('startDate', e.target.value)}
            required
          />
        )}
      </AccessibleField>

      <AccessibleField id="emp-end-date" label="End Date (Optional)" error={errors.endDate}>
        {(p) => (
          <Input
            {...p}
            type="date" name="endDate"
            value={values.endDate}
            onChange={(e) => onChange('endDate', e.target.value)}
          />
        )}
      </AccessibleField>
    </div>
  );
}
