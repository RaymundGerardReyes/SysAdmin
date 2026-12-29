import type { EntityComboboxOption } from '@/components/ui/entity-combobox';
import type { ServiceAccountDto } from '@/features/access/accounts/api/service-accounts.client';
import type { EmployeeListItemDto } from '@/features/core/employees/api/employees.client';
import { issueCredentialRelease } from '@/features/access/credentials/api/credential-releases.client';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';

export function buildServiceAccountOptions(
  serviceAccounts: ReadonlyArray<ServiceAccountDto>,
  selectedServiceFilter: string
): ReadonlyArray<EntityComboboxOption> {
  const visibleAccounts = selectedServiceFilter
    ? serviceAccounts.filter((sa) => sa.serviceId === selectedServiceFilter)
    : serviceAccounts;

  return visibleAccounts.map((sa) => {
    const isExternalActive = sa.externalStatus.toLowerCase() === 'active';
    const accountMode = sa.isSharedAccount ? 'Shared' : 'Individual';
    const primaryLabel =
      sa.displayLabel && sa.displayLabel !== sa.accountIdentifier
        ? `${sa.displayLabel} \u2014 ${sa.accountIdentifier}`
        : sa.accountIdentifier;

    return {
      value: sa.id,
      label: primaryLabel,
      code: sa.serviceBusinessId,
      subtitle: `${sa.serviceName} \u00b7 ${accountMode} \u00b7 Verification: ${sa.verificationStatus}`,
      badge: accountMode,
      searchKeywords: `${sa.serviceName} ${sa.serviceBusinessId} ${sa.accountIdentifier} ${sa.displayLabel} ${accountMode} ${sa.verificationStatus}`,
      disabled: !isExternalActive,
      disabledReason: isExternalActive
        ? undefined
        : sa.externalStatus === 'PendingVerification'
          ? 'Choose Confirm login first'
          : `Account ${sa.externalStatus}`
    };
  });
}

/** The server also accepts people on leave, but they are deliberately not offered new seats here. */
const SEAT_ELIGIBLE_STATUSES: ReadonlySet<string> = new Set(['active', 'probationary']);

const canReceiveSeat = (employee: EmployeeListItemDto) => SEAT_ELIGIBLE_STATUSES.has(employee.status.toLowerCase());

export function buildEmployeeOptions(
  employees: ReadonlyArray<EmployeeListItemDto>,
  activeAssignedEmployeeIdsForAccount: ReadonlySet<string>,
  selectedEmployeeIds: ReadonlySet<string> = new Set()
): ReadonlyArray<EntityComboboxOption> {
  const sorted = [...employees].sort((a, b) => {
    const byEligibility = Number(canReceiveSeat(b)) - Number(canReceiveSeat(a));
    if (byEligibility !== 0) return byEligibility;
    return a.derivedFullName.localeCompare(b.derivedFullName);
  });

  return sorted.map((emp) => {
    const isActive = emp.status.toLowerCase() === 'active';
    const isAlreadyAssigned = activeAssignedEmployeeIdsForAccount.has(emp.id);
    const disabledReason = !canReceiveSeat(emp)
      ? `Status: ${emp.status}`
      : isAlreadyAssigned
        ? 'Already assigned'
        : selectedEmployeeIds.has(emp.id)
          ? 'Added'
          : undefined;

    return {
      value: emp.id,
      label: emp.derivedFullName,
      code: emp.businessId,
      subtitle: `${emp.workEmail} \u00b7 ${emp.departmentName} \u00b7 ${emp.jobTitle}`,
      badge: isActive ? emp.departmentName : emp.status,
      searchKeywords: `${emp.businessId} ${emp.derivedFullName} ${emp.workEmail} ${emp.departmentName} ${emp.jobTitle}`,
      disabled: disabledReason !== undefined,
      disabledReason
    };
  });
}

export async function tryIssueOptionalCredentialRelease(
  assignmentId: string,
  releaseTtlMinutes: string
): Promise<{
  releaseId?: string;
  portalPath?: string;
  warning: TranslatedUiError | null;
}> {
  const parsedMinutes = Number.parseInt(releaseTtlMinutes, 10);
  const expiresInMinutes =
    Number.isFinite(parsedMinutes) && parsedMinutes >= 1 && parsedMinutes <= 1440
      ? parsedMinutes
      : 15;

  try {
    const release = await issueCredentialRelease(assignmentId, { expiresInMinutes });
    return { releaseId: release.releaseId, portalPath: release.portalPath, warning: null };
  } catch (releaseErr) {
    return {
      warning:
        releaseErr instanceof ApiClientError
          ? releaseErr.translated
          : ({
              errorCode: 'CREDENTIAL_RELEASE_ISSUE_FAILED',
              summary: 'Employee seat was granted, but issuing the credential release failed.',
              actionableGuidance: 'You can re-issue a credential release from the assignment row.',
              correlationId: 'client-local'
            } as TranslatedUiError)
    };
  }
}
