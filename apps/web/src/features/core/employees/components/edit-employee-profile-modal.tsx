'use client';

import { useState, type FormEvent } from 'react';
import { z } from 'zod';
import { AccessibleField } from '@/components/forms/accessible-field';
import { OptimisticVersionGuard } from '@/components/forms/optimistic-version-guard';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Button } from '@/components/ui/button';
import { ModalDialog } from '@/components/ui/dialog';
import { Input } from '@/components/ui/input';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import {
  updateEmployeeProfile,
  type Employee360ProfileDto,
  type EmployeeProfileUpdatedDto
} from '../api/employees.client';

const editProfileSchema = z.object({
  firstName: z.string().trim().min(1, 'First name is required.').max(100),
  middleName: z.string().trim().max(100).optional().default(''),
  lastName: z.string().trim().min(1, 'Last name is required.').max(100),
  suffix: z.string().trim().max(32).optional().default(''),
  workEmail: z.string().trim().email('Enter a valid work email address.'),
  jobTitle: z.string().trim().min(2, 'Job title must be at least 2 characters.').max(120)
});

export interface EditEmployeeProfileModalProps {
  readonly open: boolean;
  readonly profile: Employee360ProfileDto;
  readonly expectedRowVersion: number;
  readonly onClose: () => void;
  readonly onUpdated: (updated: EmployeeProfileUpdatedDto) => void;
}

export function EditEmployeeProfileModal({
  open,
  profile,
  expectedRowVersion,
  onClose,
  onUpdated
}: EditEmployeeProfileModalProps) {
  const [firstName, setFirstName] = useState(profile.firstName);
  const [middleName, setMiddleName] = useState(profile.middleName ?? '');
  const [lastName, setLastName] = useState(profile.lastName);
  const [suffix, setSuffix] = useState(profile.suffix ?? '');
  const [workEmail, setWorkEmail] = useState(profile.workEmail);
  const [jobTitle, setJobTitle] = useState(profile.jobTitle);
  const [fieldErrors, setFieldErrors] = useState<Record<string, string>>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const derivedPreview = [firstName, middleName, lastName, suffix]
    .map((s) => s.trim())
    .filter(Boolean)
    .join(' ');

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;

    const parsed = editProfileSchema.safeParse({
      firstName,
      middleName,
      lastName,
      suffix,
      workEmail,
      jobTitle
    });
    if (!parsed.success) {
      const next: Record<string, string> = {};
      for (const issue of parsed.error.issues) {
        const key = String(issue.path[0] ?? '_form');
        if (!next[key]) next[key] = issue.message;
      }
      setFieldErrors(next);
      return;
    }

    setFieldErrors({});
    setApiError(null);
    setIsSubmitting(true);
    try {
      const updated = await updateEmployeeProfile(profile.id, {
        firstName: parsed.data.firstName,
        middleName: parsed.data.middleName || null,
        lastName: parsed.data.lastName,
        suffix: parsed.data.suffix || null,
        workEmail: parsed.data.workEmail,
        jobTitle: parsed.data.jobTitle,
        expectedRowVersion
      });
      onUpdated(updated);
      onClose();
    } catch (err) {
      setApiError(
        err instanceof ApiClientError
          ? err.translated
          : translateProblemDetails({ detail: 'Failed to update employee profile.' }, 500)
      );
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <ModalDialog
      open={open}
      title={`Edit Employee Profile — ${profile.businessId}`}
      description={`Derived full name preview: ${derivedPreview || '—'}`}
      onClose={() => {
        if (!isSubmitting) onClose();
      }}
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit}>
        <OptimisticVersionGuard
          expectedRowVersion={expectedRowVersion}
          hasConflict={Boolean(apiError?.isConcurrencyConflict)}
        />
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(12rem, 1fr))', gap: '0 0.75rem' }}>
          <AccessibleField id="emp-edit-first" label="First Name" error={fieldErrors.firstName} required>
            {(aria) => <Input {...aria} value={firstName} onChange={(e) => setFirstName(e.target.value)} />}
          </AccessibleField>
          <AccessibleField id="emp-edit-middle" label="Middle Name" error={fieldErrors.middleName}>
            {(aria) => <Input {...aria} value={middleName} onChange={(e) => setMiddleName(e.target.value)} />}
          </AccessibleField>
          <AccessibleField id="emp-edit-last" label="Last Name" error={fieldErrors.lastName} required>
            {(aria) => <Input {...aria} value={lastName} onChange={(e) => setLastName(e.target.value)} />}
          </AccessibleField>
          <AccessibleField id="emp-edit-suffix" label="Suffix" error={fieldErrors.suffix}>
            {(aria) => <Input {...aria} value={suffix} onChange={(e) => setSuffix(e.target.value)} />}
          </AccessibleField>
        </div>
        <AccessibleField id="emp-edit-email" label="Work Email" error={fieldErrors.workEmail} required>
          {(aria) => <Input {...aria} type="email" value={workEmail} onChange={(e) => setWorkEmail(e.target.value)} />}
        </AccessibleField>
        <AccessibleField id="emp-edit-title" label="Job Title" error={fieldErrors.jobTitle} required>
          {(aria) => <Input {...aria} value={jobTitle} onChange={(e) => setJobTitle(e.target.value)} />}
        </AccessibleField>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem', marginBlockStart: '1rem' }}>
          <Button type="button" disabled={isSubmitting} onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>
            {isSubmitting ? 'Saving...' : 'Save Profile'}
          </Button>
        </div>
      </form>
    </ModalDialog>
  );
}
