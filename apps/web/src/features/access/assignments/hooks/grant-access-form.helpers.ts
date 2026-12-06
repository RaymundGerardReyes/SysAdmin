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
      disabledReason: !isExternalActive ? `Account ${sa.externalStatus}` : undefined
    };
  });
}

export function buildEmployeeOptions(
  employees: ReadonlyArray<EmployeeListItemDto>,
  activeAssignedEmployeeIdsForAccount: ReadonlySet<string>
): ReadonlyArray<EntityComboboxOption> {
  const sorted = [...employees].sort((a, b) => {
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
      subtitle: `${emp.workEmail} \u00b7 ${emp.departmentName} \u00b7 ${emp.jobTitle}`,
      badge: isActive ? emp.departmentName : emp.status,
      searchKeywords: `${emp.businessId} ${emp.derivedFullName} ${emp.workEmail} ${emp.departmentName} ${emp.jobTitle}`,
      disabled: !isActive || isAlreadyAssigned,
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
