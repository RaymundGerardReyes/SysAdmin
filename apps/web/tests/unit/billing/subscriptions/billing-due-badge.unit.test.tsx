import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { BillingDueBadge } from '@/components/status/billing-due-badge';

describe('BillingDueBadge', () => {
  it('never renders Current when verificationStatus is Unverified', () => {
    render(
      <BillingDueBadge
        calculatedDueStatus="Current"
        verificationStatus="Unverified"
        verifiedNextDueDate={null}
      />
    );

    expect(screen.getByText('Unverified Due Date')).toBeInTheDocument();
    expect(screen.queryByText(/Current/)).not.toBeInTheDocument();
  });

  it('displays verified due status and ISO due date once verified', () => {
    render(
      <BillingDueBadge
        calculatedDueStatus="DueSoon"
        verificationStatus="Verified"
        verifiedNextDueDate="2026-12-01"
      />
    );

    expect(screen.getByText(/Due Soon.*\(2026-12-01\)/i)).toBeInTheDocument();
  });
});
