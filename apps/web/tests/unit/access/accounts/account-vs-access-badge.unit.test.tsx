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

    expect(screen.getByText('Login: Active')).toBeInTheDocument();
    expect(screen.getByText('Access: Removed')).toBeInTheDocument();
    expect(screen.getByText('Shared login')).toBeInTheDocument();
  });

  it('highlights PendingOffboarding seat without misreporting provider account as deactivated', () => {
    render(
      <AccountVsAccessBadge
        externalAccountStatus="Active"
        employeeAccessStatus="PendingOffboarding"
      />
    );

    expect(screen.getByText('Login: Active')).toBeInTheDocument();
    expect(screen.getByText('Access: To be removed')).toBeInTheDocument();
    expect(screen.queryByText('Shared login')).not.toBeInTheDocument();
  });
});
