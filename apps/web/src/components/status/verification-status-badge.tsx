import { Badge, type BadgeTone } from '@/components/ui/badge';

export interface VerificationStatusBadgeProps {
  readonly verificationStatus?: string;
  readonly status?: string;
}

export function VerificationStatusBadge({ verificationStatus, status }: VerificationStatusBadgeProps) {
  const effective = verificationStatus ?? status ?? 'Unverified';
  const tone: BadgeTone =
    effective === 'Verified'
      ? 'success'
      : effective === 'VerificationFailed'
        ? 'danger'
        : 'warning';

  return <Badge tone={tone}>Provider: {effective}</Badge>;
}
