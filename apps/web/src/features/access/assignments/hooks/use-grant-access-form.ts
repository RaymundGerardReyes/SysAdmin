'use client';

import { useEffect, useMemo, useRef, useState, type FormEvent } from 'react';
import { createIdempotencyKey } from '@/lib/api/idempotency';
import type { ServiceAccountDto } from '@/features/access/accounts/api/service-accounts.client';
import type { EmployeeListItemDto } from '@/features/core/employees/api/employees.client';
import type { ServiceEmployeeAccessItemDto } from '../api/assignments.client';
import { useGrantAccessLookups } from './use-grant-access-lookups';
import { grantAccessSchema } from '../schemas/access-assignment.schema';
import type { GrantedAssignmentPayload } from '../components/grant-access-modal';
import { buildEmployeeOptions, buildServiceAccountOptions } from './grant-access-form.helpers';
import { grantSeats, mergeOutcomes, type SeatOutcome } from './grant-seats';
import { resolveAccountLookupState, resolveNoticeEligibility } from './service-account-eligibility';

export interface GrantFieldErrors {
  readonly serviceAccountId?: string;
  readonly employeeIds?: string;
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
  const [selectedEmployees, setSelectedEmployees] = useState<ReadonlyArray<EmployeeListItemDto>>([]);
  const [accessRole, setAccessRole] = useState('Member');
  const [sendCredentialViaChat, setSendCredentialViaChat] = useState(false);
  const [releaseTtlMinutes, setReleaseTtlMinutes] = useState('15');
  const [progress, setProgress] = useState<{ done: number; total: number } | null>(null);
  const [outcomes, setOutcomes] = useState<ReadonlyArray<SeatOutcome> | null>(null);
  const [fieldErrors, setFieldErrors] = useState<GrantFieldErrors>({});
  const idempotencyKeys = useRef(new Map<string, string>());

  const lookups = useGrantAccessLookups(open, scopedServiceId, initialServiceAccounts);
  const isSubmitting = progress !== null;

  useEffect(() => {
    if (!open) return;
    setSelectedServiceFilter(scopedServiceId ?? '');
    setServiceAccountId('');
    setSelectedEmployees([]);
    setAccessRole('Member');
    setSendCredentialViaChat(false);
    setReleaseTtlMinutes('15');
    setFieldErrors({});
    setOutcomes(null);
    setProgress(null);
    idempotencyKeys.current.clear();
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

  const alreadyAssignedIds = useMemo<ReadonlySet<string>>(
    () =>
      new Set(
        existingAssignments
          .filter((a) => serviceAccountId && a.serviceAccountId === serviceAccountId && a.status !== 'Removed')
          .map((a) => a.employeeId)
      ),
    [existingAssignments, serviceAccountId]
  );

  const employeeOptions = useMemo(
    () => buildEmployeeOptions(lookups.employees, alreadyAssignedIds, new Set(selectedEmployees.map((e) => e.id))),
    [lookups.employees, alreadyAssignedIds, selectedEmployees]
  );

  const selectedServiceAccount = useMemo(
    () => lookups.serviceAccounts.find((sa) => sa.id === serviceAccountId) ?? null,
    [lookups.serviceAccounts, serviceAccountId]
  );
  const noticeEligibility = resolveNoticeEligibility(selectedServiceAccount);

  const addEmployee = (employeeId: string) => {
    const employee = lookups.employees.find((e) => e.id === employeeId);
    if (!employee) return;
    setSelectedEmployees((prev) => (prev.some((e) => e.id === employeeId) ? prev : [...prev, employee]));
    setFieldErrors((prev) => ({ ...prev, employeeIds: undefined }));
  };

  const removeEmployee = (employeeId: string) =>
    setSelectedEmployees((prev) => prev.filter((e) => e.id !== employeeId));

  const idempotencyKeyFor = (role: string) => (employeeId: string) => {
    const scope = `${serviceAccountId}|${employeeId}|${role}`;
    const key = idempotencyKeys.current.get(scope) ?? createIdempotencyKey('acc-grant');
    idempotencyKeys.current.set(scope, key);
    return key;
  };

  const run = async (employees: ReadonlyArray<EmployeeListItemDto>, role: string) => {
    if (!selectedServiceAccount) return;
    setProgress({ done: 0, total: employees.length });
    try {
      const results = await grantSeats({
        account: selectedServiceAccount,
        employees,
        accessRole: role,
        noticeTtlMinutes: sendCredentialViaChat && noticeEligibility === 'eligible' ? releaseTtlMinutes : null,
        alreadyAssignedIds,
        idempotencyKeyFor: idempotencyKeyFor(role),
        onGranted,
        onProgress: (done) => setProgress({ done, total: employees.length })
      });
      const merged = outcomes ? mergeOutcomes(outcomes, results) : results;
      const isOneCleanGrant =
        merged.length === 1 && (merged[0].kind === 'granted' || merged[0].kind === 'notice-queued');
      if (isOneCleanGrant) onClose();
      else setOutcomes(merged);
    } finally {
      setProgress(null);
    }
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;
    setFieldErrors({});

    const parsed = grantAccessSchema.safeParse({
      // An account that vanished on refresh must be chosen again, never submitted silently.
      serviceAccountId: selectedServiceAccount?.id ?? '',
      employeeIds: selectedEmployees.map((employee) => employee.id),
      accessRole
    });
    if (!parsed.success) {
      const nextErrors: Record<string, string> = {};
      for (const issue of parsed.error.issues) {
        const key = String(issue.path[0] ?? '');
        if (key && !nextErrors[key]) nextErrors[key] = issue.message;
      }
      setFieldErrors(nextErrors);
      return;
    }
    await run(selectedEmployees, parsed.data.accessRole);
  };

  const retryFailed = async () => {
    if (isSubmitting || !outcomes) return;
    await run(outcomes.filter((o) => o.kind === 'failed').map((o) => o.employee), accessRole.trim());
  };

  return {
    ...lookups,
    loadError: lookups.accountsError ?? lookups.employeesError,
    accountLookupState: resolveAccountLookupState({
      accounts: lookups.serviceAccounts,
      isLoading: lookups.isLoading,
      hasLoaded: lookups.hasLoadedAccounts,
      hasError: lookups.accountsError !== null
    }),
    selectedServiceFilter,
    setSelectedServiceFilter,
    serviceAccountId,
    setServiceAccountId,
    selectedEmployees,
    addEmployee,
    removeEmployee,
    alreadyAssignedIds,
    accessRole,
    setAccessRole,
    sendCredentialViaChat,
    setSendCredentialViaChat,
    releaseTtlMinutes,
    setReleaseTtlMinutes,
    noticeEligibility,
    isSubmitting,
    progress,
    outcomes,
    retryFailed,
    fieldErrors,
    setFieldErrors,
    serviceFilterOptions,
    serviceAccountOptions,
    employeeOptions,
    selectedServiceAccount,
    handleSubmit
  };
}

export type GrantAccessForm = ReturnType<typeof useGrantAccessForm>;
