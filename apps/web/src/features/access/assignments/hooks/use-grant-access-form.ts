'use client';

import { useEffect, useMemo, useState, type FormEvent } from 'react';
import type { EntityComboboxOption } from '@/components/ui/entity-combobox';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import {
  grantEmployeeAccess,
  type ServiceEmployeeAccessItemDto
} from '../api/assignments.client';
import { useGrantAccessLookups } from './use-grant-access-lookups';
import { grantAccessSchema } from '../schemas/access-assignment.schema';
import type { GrantedAssignmentPayload } from '../components/grant-access-modal';

export interface GrantFieldErrors {
  readonly serviceAccountId?: string;
  readonly employeeId?: string;
  readonly accessRole?: string;
}

export interface UseGrantAccessFormArgs {
  readonly open: boolean;
  readonly scopedServiceId?: string;
  readonly existingAssignments: ReadonlyArray<ServiceEmployeeAccessItemDto>;
  readonly onGranted: (assignment: GrantedAssignmentPayload) => void;
  readonly onClose: () => void;
}

export function useGrantAccessForm({
  open,
  scopedServiceId,
  existingAssignments,
  onGranted,
  onClose
}: UseGrantAccessFormArgs) {
  const [selectedServiceFilter, setSelectedServiceFilter] = useState(scopedServiceId ?? '');
  const [serviceAccountId, setServiceAccountId] = useState('');
  const [employeeId, setEmployeeId] = useState('');
  const [accessRole, setAccessRole] = useState('Member');
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [fieldErrors, setFieldErrors] = useState<GrantFieldErrors>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const lookups = useGrantAccessLookups(open, scopedServiceId);

  useEffect(() => {
    if (!open) return;
    setSelectedServiceFilter(scopedServiceId ?? '');
    setServiceAccountId('');
    setEmployeeId('');
    setAccessRole('Member');
    setFieldErrors({});
    setApiError(null);
    setIsSubmitting(false);
  }, [open, scopedServiceId]);

  const serviceFilterOptions = useMemo(
    () => [
      { value: '', label: `All Applications (${lookups.services.length})` },
      ...lookups.services.map((svc) => ({
        value: svc.serviceId,
        label: `${svc.serviceName} (${svc.serviceBusinessId})`
      }))
    ],
    [lookups.services]
  );

  const serviceAccountOptions = useMemo<ReadonlyArray<EntityComboboxOption>>(() => {
    const visibleAccounts = selectedServiceFilter
      ? lookups.serviceAccounts.filter((sa) => sa.serviceId === selectedServiceFilter)
      : lookups.serviceAccounts;

    return visibleAccounts.map((sa) => {
      const isExternalActive = sa.externalStatus.toLowerCase() === 'active';
      const accountMode = sa.isSharedAccount ? 'Shared' : 'Individual';
      const primaryLabel =
        sa.displayLabel && sa.displayLabel !== sa.accountIdentifier
          ? `${sa.displayLabel} — ${sa.accountIdentifier}`
          : sa.accountIdentifier;

      return {
        value: sa.id,
        label: primaryLabel,
        code: sa.serviceBusinessId,
        subtitle: `${sa.serviceName} · ${accountMode} · Verification: ${sa.verificationStatus}`,
        badge: accountMode,
        searchKeywords: `${sa.serviceName} ${sa.serviceBusinessId} ${sa.accountIdentifier} ${sa.displayLabel} ${accountMode} ${sa.verificationStatus}`,
        disabled: !isExternalActive,
        disabledReason: !isExternalActive ? `Account ${sa.externalStatus}` : undefined
      };
    });
  }, [lookups.serviceAccounts, selectedServiceFilter]);

  const activeAssignedEmployeeIdsForAccount = useMemo(() => {
    if (!serviceAccountId) return new Set<string>();
    return new Set(
      existingAssignments
        .filter((a) => a.serviceAccountId === serviceAccountId && a.status !== 'Removed')
        .map((a) => a.employeeId)
    );
  }, [existingAssignments, serviceAccountId]);

  const employeeOptions = useMemo<ReadonlyArray<EntityComboboxOption>>(() => {
    const sorted = [...lookups.employees].sort((a, b) => {
      const aActive = a.status.toLowerCase() === 'active' ? 0 : 1;
      const bActive = b.status.toLowerCase() === 'active' ? 0 : 1;
      if (aActive !== bActive) return aActive - bActive;
      return a.derivedFullName.localeCompare(b.derivedFullName);
    });

    return sorted.map((emp) => {
      const isActive = emp.status.toLowerCase() === 'active';
      const isAlreadyAssigned = activeAssignedEmployeeIdsForAccount.has(emp.id);
      const disabledReason = !isActive
        ? `Status: ${emp.status}`
        : isAlreadyAssigned
          ? 'Already assigned'
          : undefined;

      return {
        value: emp.id,
        label: emp.derivedFullName,
        code: emp.businessId,
        subtitle: `${emp.workEmail} · ${emp.departmentName} · ${emp.jobTitle}`,
        badge: isActive ? emp.departmentName : emp.status,
        searchKeywords: `${emp.businessId} ${emp.derivedFullName} ${emp.workEmail} ${emp.departmentName} ${emp.jobTitle}`,
        disabled: !isActive || isAlreadyAssigned,
        disabledReason
      };
    });
  }, [lookups.employees, activeAssignedEmployeeIdsForAccount]);

  const selectedServiceAccount = useMemo(
    () => lookups.serviceAccounts.find((sa) => sa.id === serviceAccountId) ?? null,
    [lookups.serviceAccounts, serviceAccountId]
  );

  const selectedEmployee = useMemo(
    () => lookups.employees.find((emp) => emp.id === employeeId) ?? null,
    [lookups.employees, employeeId]
  );

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;

    setFieldErrors({});
    setApiError(null);

    const parsed = grantAccessSchema.safeParse({ serviceAccountId, employeeId, accessRole });
    if (!parsed.success) {
      const nextErrors: Record<string, string> = {};
      for (const issue of parsed.error.issues) {
        const key = String(issue.path[0] ?? '');
        if (key && !nextErrors[key]) nextErrors[key] = issue.message;
      }
      setFieldErrors(nextErrors);
      return;
    }

    setIsSubmitting(true);
    try {
      const res = await grantEmployeeAccess(parsed.data);
      onGranted({
        assignmentId: res.assignmentId,
        serviceId: res.serviceId,
        serviceAccountId: res.serviceAccountId,
        employeeId: res.employeeId,
        accessRole: res.accessRole,
        status: res.status,
        rowVersion: Number(res.rowVersion ?? 1),
        accountIdentifier: selectedServiceAccount?.accountIdentifier,
        isSharedAccount: selectedServiceAccount?.isSharedAccount,
        employeeBusinessId: selectedEmployee?.businessId,
        employeeFullName: selectedEmployee?.derivedFullName
      });
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) {
        setApiError(err.translated);
      } else {
        setApiError({
          errorCode: 'GRANT_REQUEST_FAILED',
          summary: 'Could not grant the employee seat.',
          actionableGuidance: 'Please retry or check application logs.',
          correlationId: 'client-local'
        } as TranslatedUiError);
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  return {
    ...lookups,
    selectedServiceFilter,
    setSelectedServiceFilter,
    serviceAccountId,
    setServiceAccountId,
    employeeId,
    setEmployeeId,
    accessRole,
    setAccessRole,
    isSubmitting,
    fieldErrors,
    setFieldErrors,
    apiError,
    serviceFilterOptions,
    serviceAccountOptions,
    employeeOptions,
    selectedServiceAccount,
    handleSubmit
  };
}
