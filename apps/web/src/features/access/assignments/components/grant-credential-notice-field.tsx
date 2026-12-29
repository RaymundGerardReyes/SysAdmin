'use client';

import Link from 'next/link';
import { Input } from '@/components/ui/input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { vendorAccountsHref } from '../hooks/service-account-eligibility';
import type { GrantAccessForm } from '../hooks/use-grant-access-form';

export function GrantCredentialNoticeField({ form }: { readonly form: GrantAccessForm }) {
  const isEligible = form.noticeEligibility === 'eligible';
  const account = form.selectedServiceAccount;

  return (
    <div className="mb-4 rounded-md border border-border-subtle p-3">
      <label className="flex min-h-6 items-center gap-2 text-sm font-semibold">
        <input
          type="checkbox"
          name="sendCredentialViaChat"
          aria-describedby="grant-notice-help"
          checked={isEligible && form.sendCredentialViaChat}
          disabled={!isEligible || form.isSubmitting}
          onChange={(e) => form.setSendCredentialViaChat(e.target.checked)}
        />
        Send the login by Google Chat
      </label>
      <div id="grant-notice-help" className="mt-1 text-xs text-text-muted">
        {isEligible ? (
          'Sends each employee a short-lived, one-time link to the protected portal. Passwords are never sent in Google Chat.'
        ) : form.noticeEligibility === 'no-account' ? (
          'Choose a login above first. This works for logins with a saved password. Company sign-in (SSO) has no password, so there is nothing to send.'
        ) : (
          <>
            {account?.accountIdentifier} has no saved password, so there is nothing to send. If employees use company
            sign-in (SSO), no notification is needed. If it does have a password, choose Edit login in{' '}
            <Link href={vendorAccountsHref(account?.serviceId)}>its logins</Link> and add the password.
          </>
        )}
      </div>
      {isEligible && form.sendCredentialViaChat ? (
        <div className="mt-2">
          <AccessibleField
            id="grant-release-ttl"
            label="How long the link works (minutes)"
            hint="1 to 1440 minutes (default 15)."
          >
            {(p) => (
              <Input
                {...p}
                type="number"
                min={1}
                max={1440}
                name="releaseTtlMinutes"
                value={form.releaseTtlMinutes}
                onChange={(e) => form.setReleaseTtlMinutes(e.target.value)}
              />
            )}
          </AccessibleField>
        </div>
      ) : null}
    </div>
  );
}
