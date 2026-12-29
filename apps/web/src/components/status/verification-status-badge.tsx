import { Badge, type BadgeTone } from '@/components/ui/badge';

const PLAIN_RESULT: Readonly<Record<string, string>> = {
  Verified: 'Confirmed working',
  VerificationFailed: 'Did not work',
  Stale: 'Check again',
  Unverified: 'Not checked yet'
};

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

  return <Badge tone={tone}>{PLAIN_RESULT[effective] ?? effective}</Badge>;
}
