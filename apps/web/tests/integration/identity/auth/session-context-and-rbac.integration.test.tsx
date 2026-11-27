import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { RoleAwareNav } from '@/components/navigation/role-aware-nav';
import { SessionContextProvider, useSessionContext } from '@/features/identity/auth/hooks/use-session-context';

function ProbePermissions() {
  const { can, hasRole } = useSessionContext();
  return (
    <div>
      <span>FinanceRole:{String(hasRole(['Finance']))}</span>
      <span>SecurityRole:{String(hasRole(['SecurityAdmin']))}</span>
      <span>BillingPerm:{String(can('billing:write'))}</span>
    </div>
  );
}

describe('SessionContext & RoleAwareNav RBAC integration', () => {
  it('filters primary navigation items strictly to the authenticated session roles', () => {
    const financeSession = {
      actorId: 'usr-fin',
      email: 'finance@eduquest.internal',
      displayName: 'Finance Controller',
      sessionId: 'sess-fin-1',
      roles: ['Finance'],
      permissions: ['billing:read', 'billing:write'],
      isAuthenticated: true
    };

    render(
      <SessionContextProvider session={financeSession}>
        <RoleAwareNav session={financeSession} />
        <ProbePermissions />
      </SessionContextProvider>
    );

    expect(screen.getByRole('link', { name: 'Subscriptions & Ledger' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Identity & Sessions' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Migration Control Plane' })).not.toBeInTheDocument();
    expect(screen.getByText('FinanceRole:true')).toBeInTheDocument();
    expect(screen.getByText('SecurityRole:false')).toBeInTheDocument();
    expect(screen.getByText('BillingPerm:true')).toBeInTheDocument();
  });
});
