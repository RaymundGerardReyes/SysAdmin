import Link from 'next/link';
import { AccountVsAccessBadge } from '@/components/status/account-vs-access-badge';
import { WorkspacePanel } from '@/components/ui/workspace-panel';
import type { ServiceAccountDto } from '../api/service-accounts.client';

/** Read-only list of the logins behind a subscription, so billing and sign-in details are found together. */
export function ServiceLoginsSummary({ serviceId, serviceName, accounts }: {
  readonly serviceId: string; readonly serviceName: string; readonly accounts: ReadonlyArray<ServiceAccountDto>;
}) {
  return (
    <WorkspacePanel title={`Logins for ${serviceName}`} subtitle="The email addresses and passwords people use to sign in."
      action={<Link className="eq-btn no-underline" href={`/access/services/${encodeURIComponent(serviceId)}/accounts`}>Manage logins</Link>}>
      {accounts.length === 0 ? (
        <p className="text-sm text-text-muted">No logins yet. Choose Manage logins to add the email and password for {serviceName}.</p>
      ) : (
        <ul className="grid list-none gap-3 p-0">
          {accounts.map((account) => (
            <li key={account.id} className="flex flex-wrap items-center justify-between gap-3 rounded-lg border border-border-subtle p-3 text-sm">
              <div className="min-w-0">
                <strong className="block wrap-anywhere">{account.accountIdentifier}</strong>
                <span className="text-text-muted">
                  {account.displayLabel} · {account.hasStoredPassword ? 'Password saved' : 'No password saved'}
                </span>
              </div>
              <AccountVsAccessBadge externalAccountStatus={account.externalStatus} isSharedAccount={account.isSharedAccount} />
            </li>
          ))}
        </ul>
      )}
    </WorkspacePanel>
  );
}
