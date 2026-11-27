import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { AccountVsAccessBadge } from '@/components/status/account-vs-access-badge';

describe('AccountVsAccessBadge', () => {
  it('separates active shared provider account status from removed internal employee seat', () => {
    render(
      <AccountVsAccessBadge
        externalAccountStatus="Active"
        employeeAccessStatus="Removed"
        isSharedAccount
      />
    );

    expect(screen.getByText('Provider Account: Active')).toBeInTheDocument();
    expect(screen.getByText('Employee Seat: Removed')).toBeInTheDocument();
    expect(screen.getByText('Shared Credential')).toBeInTheDocument();
  });

  it('highlights PendingOffboarding seat without misreporting provider account as deactivated', () => {
    render(
      <AccountVsAccessBadge
        externalAccountStatus="Active"
        employeeAccessStatus="PendingOffboarding"
      />
    );

    expect(screen.getByText('Provider Account: Active')).toBeInTheDocument();
    expect(screen.getByText('Employee Seat: PendingOffboarding')).toBeInTheDocument();
    expect(screen.queryByText('Shared Credential')).not.toBeInTheDocument();
  });
});
