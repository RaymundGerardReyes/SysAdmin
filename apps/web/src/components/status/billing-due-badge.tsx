import { Badge, type BadgeTone } from '@/components/ui/badge';

export interface BillingDueBadgeProps {
  readonly calculatedDueStatus: string;
  readonly verificationStatus?: string;
  readonly verifiedNextDueDate?: string | null;
}

const DUE_TONE_MAP: Record<string, { label: string; tone: BadgeTone }> = {
  Unverified: { label: 'Unverified Due Date', tone: 'warning' },
  Current: { label: 'Current', tone: 'success' },
  Upcoming: { label: 'Upcoming (<= 30d)', tone: 'info' },
  DueSoon: { label: 'Due Soon (<= 7d)', tone: 'warning' },
  Overdue: { label: 'Overdue', tone: 'danger' },
  Inactive: { label: 'Inactive', tone: 'neutral' }
};

export function BillingDueBadge({
  calculatedDueStatus,
  verificationStatus,
  verifiedNextDueDate
}: BillingDueBadgeProps) {
  const effectiveStatus =
    verificationStatus && verificationStatus !== 'Verified' ? 'Unverified' : calculatedDueStatus;
  const mapped = DUE_TONE_MAP[effectiveStatus] ?? {
    label: effectiveStatus,
    tone: 'neutral' as BadgeTone
  };

  return (
    <Badge tone={mapped.tone}>
      {mapped.label}
      {verifiedNextDueDate && effectiveStatus !== 'Unverified' ? ` (${verifiedNextDueDate})` : ''}
    </Badge>
  );
}
