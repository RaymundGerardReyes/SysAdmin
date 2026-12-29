'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import { normalizeComboboxQueryTokens } from '@/components/ui/entity-combobox-listbox';
import {
  listServiceAccounts,
  type ServiceAccountDto
} from '@/features/access/accounts/api/service-accounts.client';
import {
  listEmployees,
  type EmployeeListItemDto
} from '@/features/core/employees/api/employees.client';

const MAX_EMPLOYEE_LOOKUP_PAGES = 10;
const REMOTE_SEARCH_DEBOUNCE_MS = 250;

export interface ServiceFilterOption {
  readonly serviceId: string;
  readonly serviceBusinessId: string;
  readonly serviceName: string;
}

export interface UseGrantAccessLookupsResult {
  readonly serviceAccounts: ReadonlyArray<ServiceAccountDto>;
  readonly employees: ReadonlyArray<EmployeeListItemDto>;
  readonly services: ReadonlyArray<ServiceFilterOption>;
  readonly isLoading: boolean;
  readonly isSearchingEmployees: boolean;
  readonly isEmployeeListTruncated: boolean;
  readonly hasLoadedAccounts: boolean;
  readonly accountsError: TranslatedUiError | null;
  readonly employeesError: TranslatedUiError | null;
  readonly setEmployeeSearchQuery: (rawQuery: string) => void;
  readonly reload: () => void;
}

function toLookupError(reason: unknown, what: string): TranslatedUiError {
  if (reason instanceof ApiClientError) return reason.translated;
  return {
    ...translateProblemDetails({ detail: `Could not load ${what}.` }, 0),
    errorCode: 'LOOKUP_LOAD_FAILED',
    actionableGuidance: 'Check your network connection, then choose Retry Lookup.'
  };
}

async function fetchAllEmployeesCapped(): Promise<{
  items: EmployeeListItemDto[];
  isTruncated: boolean;
}> {
  const collected: EmployeeListItemDto[] = [];
  const seenIds = new Set<string>();
  let cursor: string | undefined = undefined;
  let pagesFetched = 0;
  let isTruncated = false;

  while (pagesFetched < MAX_EMPLOYEE_LOOKUP_PAGES) {
    const page = await listEmployees(cursor);
    pagesFetched += 1;

    for (const emp of page.items) {
      if (!seenIds.has(emp.id)) {
        seenIds.add(emp.id);
        collected.push(emp);
      }
    }

    if (!page.hasMore || !page.nextCursor) {
      break;
    }

    if (pagesFetched >= MAX_EMPLOYEE_LOOKUP_PAGES) {
      isTruncated = true;
      break;
    }

    cursor = page.nextCursor;
  }

  return { items: collected, isTruncated };
}

export function useGrantAccessLookups(
  open: boolean,
  scopedServiceId?: string,
  initialServiceAccounts: ReadonlyArray<ServiceAccountDto> = []
): UseGrantAccessLookupsResult {
  const [serviceAccounts, setServiceAccounts] =
    useState<ReadonlyArray<ServiceAccountDto>>(initialServiceAccounts);
  const [baseEmployees, setBaseEmployees] = useState<ReadonlyArray<EmployeeListItemDto>>([]);
  const [remoteMatchedEmployees, setRemoteMatchedEmployees] = useState<ReadonlyArray<EmployeeListItemDto>>([]);
  const [employeeSearchQuery, setEmployeeSearchQuery] = useState('');
  const [isLoading, setIsLoading] = useState(false);
  const [isSearchingEmployees, setIsSearchingEmployees] = useState(false);
  const [isEmployeeListTruncated, setIsEmployeeListTruncated] = useState(false);
  const [hasLoadedAccounts, setHasLoadedAccounts] = useState(false);
  const [accountsError, setAccountsError] = useState<TranslatedUiError | null>(null);
  const [employeesError, setEmployeesError] = useState<TranslatedUiError | null>(null);
  const [reloadToken, setReloadToken] = useState(0);

  const reload = useCallback(() => {
    setReloadToken((prev) => prev + 1);
  }, []);

  useEffect(() => {
    if (!open) return;
    const handleLiveSync = () => reload();
    window.addEventListener('focus', handleLiveSync);
    window.addEventListener('eduquest:service-accounts-changed', handleLiveSync);
    return () => {
      window.removeEventListener('focus', handleLiveSync);
      window.removeEventListener('eduquest:service-accounts-changed', handleLiveSync);
    };
  }, [open, reload]);

  useEffect(() => {
    if (!open) return;

    let cancelled = false;
    setIsLoading(true);
    setAccountsError(null);
    setEmployeesError(null);
    setRemoteMatchedEmployees([]);
    setEmployeeSearchQuery('');

    Promise.allSettled([listServiceAccounts(scopedServiceId), fetchAllEmployeesCapped()])
      .then(([accountsOutcome, employeesOutcome]) => {
        if (cancelled) return;
        if (accountsOutcome.status === 'fulfilled') {
          setServiceAccounts(accountsOutcome.value);
          setHasLoadedAccounts(true);
        } else {
          setAccountsError(toLookupError(accountsOutcome.reason, 'logins'));
        }
        if (employeesOutcome.status === 'fulfilled') {
          setBaseEmployees(employeesOutcome.value.items);
          setIsEmployeeListTruncated(employeesOutcome.value.isTruncated);
        } else {
          setEmployeesError(toLookupError(employeesOutcome.reason, 'employees'));
        }
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [open, scopedServiceId, reloadToken]);

  // Remote fallback ONLY when MAX_EMPLOYEE_LOOKUP_PAGES truncated the initial directory load
  useEffect(() => {
    if (!open || !isEmployeeListTruncated) return;
    const normalized = normalizeComboboxQueryTokens(employeeSearchQuery, '@').join(' ').trim();
    if (normalized.length < 2) {
      setRemoteMatchedEmployees([]);
      setIsSearchingEmployees(false);
      return;
    }

    let cancelled = false;
    setIsSearchingEmployees(true);
    const timer = setTimeout(() => {
      listEmployees({ search: normalized, limit: 50 })
        .then((page) => {
          if (!cancelled) setRemoteMatchedEmployees(page.items);
        })
        .catch(() => {
          // Keep locally cached results available if transient remote lookup fails
        })
        .finally(() => {
          if (!cancelled) setIsSearchingEmployees(false);
        });
    }, REMOTE_SEARCH_DEBOUNCE_MS);

    return () => {
      cancelled = true;
      clearTimeout(timer);
    };
  }, [open, isEmployeeListTruncated, employeeSearchQuery]);

  const employees = useMemo<ReadonlyArray<EmployeeListItemDto>>(() => {
    if (remoteMatchedEmployees.length === 0) return baseEmployees;
    const merged = new Map<string, EmployeeListItemDto>();
    for (const emp of baseEmployees) merged.set(emp.id, emp);
    for (const emp of remoteMatchedEmployees) merged.set(emp.id, emp);
    return Array.from(merged.values());
  }, [baseEmployees, remoteMatchedEmployees]);

  const services = useMemo<ReadonlyArray<ServiceFilterOption>>(() => {
    const byId = new Map<string, ServiceFilterOption>();
    for (const account of serviceAccounts) {
      if (!byId.has(account.serviceId)) {
        byId.set(account.serviceId, {
          serviceId: account.serviceId,
          serviceBusinessId: account.serviceBusinessId,
          serviceName: account.serviceName
        });
      }
    }
    return Array.from(byId.values()).sort((a, b) => a.serviceName.localeCompare(b.serviceName));
  }, [serviceAccounts]);

  return {
    hasLoadedAccounts,
    accountsError,
    employeesError,
    serviceAccounts,
    employees,
    services,
    isLoading,
    isSearchingEmployees,
    isEmployeeListTruncated,
    setEmployeeSearchQuery,
    reload
  };
}
