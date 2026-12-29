import type { ServiceAccountDto } from '@/features/access/accounts/api/service-accounts.client';

export type AccountLookupState = 'loading' | 'failed' | 'none' | 'none-active' | 'ready';

export function resolveAccountLookupState(args: {
  readonly accounts: ReadonlyArray<ServiceAccountDto>;
  readonly isLoading: boolean;
  readonly hasLoaded: boolean;
  readonly hasError: boolean;
}): AccountLookupState {
  if (args.accounts.length === 0) {
    if (args.hasError) return 'failed';
    return args.isLoading || !args.hasLoaded ? 'loading' : 'none';
  }
  return args.accounts.some((a) => a.externalStatus.toLowerCase() === 'active') ? 'ready' : 'none-active';
}

export const ACCOUNT_EMPTY_LABELS: Record<AccountLookupState, string> = {
  loading: 'Loading logins...',
  failed: 'Logins could not be loaded. Choose Try again.',
  none: 'No logins are saved yet.',
  'none-active': 'No logins match your search.',
  ready: 'No logins match your search.'
};

export type NoticeEligibility = 'no-account' | 'no-stored-password' | 'eligible';

/** Mirrors the server rule: only an account with a saved password has something to send. */
export function resolveNoticeEligibility(account: ServiceAccountDto | null): NoticeEligibility {
  if (!account) return 'no-account';
  return account.hasStoredPassword ? 'eligible' : 'no-stored-password';
}

/** Where logins are added, confirmed and given a password. */
export function vendorAccountsHref(serviceId?: string): string {
  return serviceId ? `/access/services/${encodeURIComponent(serviceId)}/accounts` : '/access/services';
}
