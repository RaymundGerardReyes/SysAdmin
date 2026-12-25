import { Badge } from '@/components/ui/badge';

export interface AccountVsAccessBadgeProps {
  readonly externalAccountStatus: string;
  readonly employeeAccessStatus?: string;
  readonly isSharedAccount?: boolean;
}

export function AccountVsAccessBadge({
  externalAccountStatus,
  employeeAccessStatus,
  isSharedAccount = false
}: AccountVsAccessBadgeProps) {
  const accountTone =
    externalAccountStatus === 'Active'
      ? 'success'
      : externalAccountStatus === 'Suspended' || externalAccountStatus === 'Deactivated'
        ? 'danger'
        : 'warning';

  const accessTone =
    employeeAccessStatus === 'Active'
      ? 'success'
      : employeeAccessStatus === 'PendingOffboarding'
        ? 'warning'
        : 'neutral';

  return (
    <div style={{ display: 'inline-flex', flexWrap: 'wrap', gap: '0.375rem', alignItems: 'center' }}>
      <Badge tone={accountTone}>Provider Account: {externalAccountStatus}</Badge>
      {employeeAccessStatus ? <Badge tone={accessTone}>Employee Seat: {employeeAccessStatus}</Badge> : null}
      {isSharedAccount ? <Badge tone="warning">Shared Credential</Badge> : null}
    </div>
  );
}
