import { Badge } from '@/components/ui/badge';

const PLAIN_STATUS: Readonly<Record<string, string>> = {
  PendingVerification: 'Not confirmed yet',
  PendingOffboarding: 'To be removed'
};

const plain = (status: string) => PLAIN_STATUS[status] ?? status;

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
      <Badge tone={accountTone}>Login: {plain(externalAccountStatus)}</Badge>
      {employeeAccessStatus ? <Badge tone={accessTone}>Access: {plain(employeeAccessStatus)}</Badge> : null}
      {isSharedAccount ? <Badge tone="warning">Shared login</Badge> : null}
    </div>
  );
}
