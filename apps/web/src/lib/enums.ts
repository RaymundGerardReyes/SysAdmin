export interface NumericEnumOption {
  readonly value: string;
  readonly label: string;
}

export const EXTERNAL_ACCOUNT_STATUS_OPTIONS: readonly NumericEnumOption[] = [
  { value: '1', label: 'Active' },
  { value: '2', label: 'Suspended' },
  { value: '3', label: 'Deactivated' },
  { value: '4', label: 'PendingVerification' }
];

export const BILLING_CYCLE_OPTIONS: readonly NumericEnumOption[] = [
  { value: '1', label: 'Monthly' },
  { value: '2', label: 'Quarterly' },
  { value: '3', label: 'Annual' },
  { value: '4', label: 'One-Time' }
];

export const EMPLOYMENT_STATUS_OPTIONS: readonly NumericEnumOption[] = [
  { value: '1', label: 'Probationary' },
  { value: '2', label: 'Active' },
  { value: '3', label: 'OnLeave' },
  { value: '4', label: 'Resigned' },
  { value: '5', label: 'Terminated' },
  { value: '6', label: 'Inactive' }
];

export const QUALITY_DISPOSITION_OPTIONS: readonly NumericEnumOption[] = [
  { value: '2', label: 'WarningAccepted' },
  { value: '3', label: 'Remediated' },
  { value: '4', label: 'ExcludedByRule' }
];

export const NOTIFICATION_SEVERITY_OPTIONS: readonly NumericEnumOption[] = [
  { value: '1', label: 'Info' },
  { value: '2', label: 'Warning' },
  { value: '3', label: 'High' },
  { value: '4', label: 'Critical' }
];

export const NOTIFICATION_TRIGGER_OPTIONS: readonly NumericEnumOption[] = [
  { value: '1', label: 'Employee Offboarding' },
  { value: '2', label: 'Access Granted' },
  { value: '3', label: 'Access Removed' },
  { value: '4', label: 'Subscription Due Soon' },
  { value: '5', label: 'Subscription Overdue' },
  { value: '6', label: 'Subscription Due Verified' },
  { value: '7', label: 'Payment Recorded' },
  { value: '8', label: 'Payment Voided' },
  { value: '9', label: 'Service Account Unverified' },
  { value: '10', label: 'Record Fields Restored' },
  { value: '11', label: 'Heading Section Visibility Changed' },
  { value: '12', label: 'User Sessions Revoked' },
  { value: '13', label: 'Migration Rehearsal Completed' }
];
