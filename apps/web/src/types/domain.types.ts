export interface CursorPage<T> {
  readonly items: ReadonlyArray<T>;
  readonly nextCursor: string | null;
  readonly hasMore: boolean;
}

export interface ProblemDetailsError {
  readonly status: number;
  readonly title: string;
  readonly detail: string;
  readonly errorCode: string;
  readonly correlationId: string;
  readonly errors?: Record<string, ReadonlyArray<string>>;
  readonly fieldErrors?: Record<string, ReadonlyArray<string>>;
}

export type CalculatedDueStatus = 'Unverified' | 'Current' | 'Upcoming' | 'DueSoon' | 'Overdue' | 'Inactive';
export type EmployeeAccessStatus = 'Active' | 'PendingOffboarding' | 'Removed';
export type ExternalAccountStatus = 'Active' | 'Suspended' | 'Deactivated' | 'PendingVerification';
export type ProviderVerificationStatus = 'Unverified' | 'Verified' | 'VerificationFailed' | 'Stale';
