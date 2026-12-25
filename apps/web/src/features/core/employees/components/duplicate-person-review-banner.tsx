'use client';

import { useState } from 'react';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Button } from '@/components/ui/button';
import { resolveDuplicatePerson } from '../api/employees.client';

export interface DuplicatePersonReviewBannerProps {
  readonly employeeId: string;
  readonly duplicateReviewStatus: string;
  readonly potentialDuplicateOfEmployeeId: string | null;
  readonly expectedRowVersion: number;
  readonly onResolved?: (newStatus: string) => void;
}

export function DuplicatePersonReviewBanner({
  employeeId,
  duplicateReviewStatus,
  potentialDuplicateOfEmployeeId,
  expectedRowVersion,
  onResolved
}: DuplicatePersonReviewBannerProps) {
  const [status, setStatus] = useState(duplicateReviewStatus);

  if (status === 'Clear' || status === 'ConfirmedDistinct') {
    return null;
  }

  const handleConfirmDistinct = async () => {
    const res = await resolveDuplicatePerson(employeeId, {
      mergeIntoPrimary: false,
      primaryEmployeeId: potentialDuplicateOfEmployeeId,
      auditReason: 'Verified distinct employee identity against HR onboarding packet.',
      expectedRowVersion
    });
    setStatus(res.duplicateReviewStatus);
    onResolved?.(res.duplicateReviewStatus);
  };

  return (
    <AlertBanner
      tone="warning"
      title="Potential Duplicate Person Flagged for HR Review"
      actions={
        <Button type="button" variant="primary" onClick={() => void handleConfirmDistinct()}>
          Confirm Distinct Person
        </Button>
      }
    >
      Candidate match employee ID: <code>{potentialDuplicateOfEmployeeId ?? 'Unknown'}</code>. Review before
      granting sensitive vendor seats.
    </AlertBanner>
  );
}
