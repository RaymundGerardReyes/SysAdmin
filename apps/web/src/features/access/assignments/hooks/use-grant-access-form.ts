'use client';

import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import type { ServiceAccountDto } from '@/features/access/accounts/api/service-accounts.client';
import {
  grantEmployeeAccess,
  type ServiceEmployeeAccessItemDto
} from '../api/assignments.client';
import { useGrantAccessLookups } from './use-grant-access-lookups';
import { grantAccessSchema } from '../schemas/access-assignment.schema';
import type { GrantedAssignmentPayload } from '../components/grant-access-modal';
import {
  buildEmployeeOptions,
  buildServiceAccountOptions,
  tryIssueOptionalCredentialRelease
} from './grant-access-form.helpers';

export interface GrantFieldErrors {
  readonly serviceAccountId?: string;
  readonly employeeId?: string;
  readonly accessRole?: string;
}

export interface UseGrantAccessFormArgs {
  readonly open: boolean;
  readonly scopedServiceId?: string;
  readonly existingAssignments: ReadonlyArray<ServiceEmployeeAccessItemDto>;
  readonly initialServiceAccounts?: ReadonlyArray<ServiceAccountDto>;
  readonly onGranted: (assignment: GrantedAssignmentPayload) => void;
  readonly onClose: () => void;
}

export function useGrantAccessForm({
  open,
  scopedServiceId,
  existingAssignments,
  initialServiceAccounts = [],
  onGranted,
  onClose
}: UseGrantAccessFormArgs) {
  const [selectedServiceFilter, setSelectedServiceFilter] = useState(scopedServiceId ?? '');
  const [serviceAccountId, setServiceAccountId] = useState('');
  const [employeeId, setEmployeeId] = useState('');
  const [accessRole, setAccessRole] = useState('Member');
  const [sendCredentialViaChat, setSendCredentialViaChat] = useState(false);
  const [releaseTtlMinutes, setReleaseTtlMinutes] = useState('15');
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [fieldErrors, setFieldErrors] = useState<GrantFieldErrors>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const lookups = useGrantAccessLookups(open, scopedServiceId, initialServiceAccounts);

  useEffect(() => {
    if (!open) return;
    setSelectedServiceFilter(scopedServiceId ?? '');
    setServiceAccountId('');
    setEmployeeId('');
    setAccessRole('Member');
    setSendCredentialViaChat(false);
    setReleaseTtlMinutes('15');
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

  const serviceAccountOptions = useMemo(
    () => buildServiceAccountOptions(lookups.serviceAccounts, selectedServiceFilter),
    [lookups.serviceAccounts, selectedServiceFilter]
  );

  const activeAssignedEmployeeIdsForAccount = useMemo(() => {
    if (!serviceAccountId) return new Set<string>();
    return new Set(
      existingAssignments
        .filter((a) => a.serviceAccountId === serviceAccountId && a.status !== 'Removed')
        .map((a) => a.employeeId)
    );
  }, [existingAssignments, serviceAccountId]);

  const employeeOptions = useMemo(
    () => buildEmployeeOptions(lookups.employees, activeAssignedEmployeeIdsForAccount),
    [lookups.employees, activeAssignedEmployeeIdsForAccount]
  );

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
      const releaseResult =
        sendCredentialViaChat && selectedServiceAccount?.credentialVaultRef
          ? await tryIssueOptionalCredentialRelease(res.assignmentId, releaseTtlMinutes)
          : { warning: null };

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
        employeeFullName: selectedEmployee?.derivedFullName,
        credentialReleaseId: releaseResult.releaseId,
        credentialReleasePortalPath: releaseResult.portalPath
      });

      if (releaseResult.warning) {
        setApiError(releaseResult.warning);
      } else {
        onClose();
      }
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
    sendCredentialViaChat,
    setSendCredentialViaChat,
    releaseTtlMinutes,
    setReleaseTtlMinutes,
    canIssueCredentialRelease: Boolean(selectedServiceAccount?.credentialVaultRef),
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
