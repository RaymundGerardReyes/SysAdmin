'use client';

import { useCallback, useEffect, useMemo, useState } from 'react';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import {
  listServiceAccounts,
  type ServiceAccountDto
} from '@/features/access/accounts/api/service-accounts.client';
import {
  listEmployees,
  type EmployeeListItemDto
} from '@/features/core/employees/api/employees.client';

/**
 * Safety ceiling when draining cursor-paginated employee lists client-side.
 * Easily covers ~40-500 active employees today; if the org grows larger,
 * swap only this hook to query `/api/v1/reporting/search` without touching UI components.
 */
const MAX_EMPLOYEE_LOOKUP_PAGES = 10;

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
  readonly isEmployeeListTruncated: boolean;
  readonly loadError: TranslatedUiError | null;
  readonly reload: () => void;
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
  scopedServiceId?: string
): UseGrantAccessLookupsResult {
  const [serviceAccounts, setServiceAccounts] = useState<ReadonlyArray<ServiceAccountDto>>([]);
  const [employees, setEmployees] = useState<ReadonlyArray<EmployeeListItemDto>>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [isEmployeeListTruncated, setIsEmployeeListTruncated] = useState(false);
  const [loadError, setLoadError] = useState<TranslatedUiError | null>(null);
  const [reloadToken, setReloadToken] = useState(0);

  const reload = useCallback(() => {
    setReloadToken((prev) => prev + 1);
  }, []);

  useEffect(() => {
    if (!open) return;

    let cancelled = false;
    setIsLoading(true);
    setLoadError(null);

    Promise.all([listServiceAccounts(scopedServiceId), fetchAllEmployeesCapped()])
      .then(([accountsResult, employeesResult]) => {
        if (cancelled) return;
        setServiceAccounts(accountsResult);
        setEmployees(employeesResult.items);
        setIsEmployeeListTruncated(employeesResult.isTruncated);
      })
      .catch((err: unknown) => {
        if (cancelled) return;
        if (err instanceof ApiClientError) {
          setLoadError(err.translated);
        } else {
          setLoadError({
            errorCode: 'LOOKUP_LOAD_FAILED',
            summary: 'Unable to load service accounts or employees.',
            actionableGuidance: 'Check your network connection and click Retry Lookup.',
            correlationId: 'client-local'
          } as TranslatedUiError);
        }
      })
      .finally(() => {
        if (!cancelled) setIsLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [open, scopedServiceId, reloadToken]);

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
    serviceAccounts,
    employees,
    services,
    isLoading,
    isEmployeeListTruncated,
    loadError,
    reload
  };
}