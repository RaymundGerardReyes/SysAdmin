'use client';

import Link from 'next/link';
import { Select } from '@/components/ui/select';
import { EntityCombobox } from '@/components/ui/entity-combobox';
import { AccessibleField } from '@/components/forms/accessible-field';
import { ACCOUNT_EMPTY_LABELS, vendorAccountsHref } from '../hooks/service-account-eligibility';
import type { GrantAccessForm } from '../hooks/use-grant-access-form';

export interface GrantAccountFieldProps {
  readonly form: GrantAccessForm;
  readonly scopedServiceId?: string;
  readonly scopedServiceLabel?: string;
}

export function GrantAccountField({ form, scopedServiceId, scopedServiceLabel }: GrantAccountFieldProps) {
  const state = form.accountLookupState;
  const serviceLabel = scopedServiceLabel ?? (scopedServiceId ? 'this service' : 'any service');

  return (
    <>
      {!scopedServiceId && form.services.length > 1 ? (
        <AccessibleField
          id="grant-service-filter"
          label="Filter by Application"
          hint="Optional: show logins for one service only."
        >
          {(p) => (
            <Select
              {...p}
              name="serviceFilter"
              value={form.selectedServiceFilter}
              options={form.serviceFilterOptions}
              disabled={form.isLoading}
              onChange={(e) => {
                const nextSvcId = e.target.value;
                form.setSelectedServiceFilter(nextSvcId);
                if (nextSvcId && form.selectedServiceAccount && form.selectedServiceAccount.serviceId !== nextSvcId) {
                  form.setServiceAccountId('');
                }
              }}
            />
          )}
        </AccessibleField>
      ) : null}

      <AccessibleField
        id="grant-sa-id"
        label="Login"
        hint="The email or username they will use to sign in."
        error={form.fieldErrors.serviceAccountId}
        required
      >
        {(p) => (
          <EntityCombobox
            {...p}
            name="serviceAccountId"
            value={form.serviceAccountId}
            options={form.serviceAccountOptions}
            loading={state === 'loading'}
            loadingLabel={ACCOUNT_EMPTY_LABELS.loading}
            emptyLabel={ACCOUNT_EMPTY_LABELS[state]}
            placeholder="Search by service, email or username..."
            onChange={(nextId) => {
              form.setServiceAccountId(nextId);
              form.setFieldErrors((prev) => ({ ...prev, serviceAccountId: undefined }));
            }}
          />
        )}
      </AccessibleField>

      {state === 'none' || state === 'none-active' ? (
        <div role="status" className="mb-5 rounded-lg border border-border-subtle bg-surface-muted p-3 text-sm">
          <strong className="block">
            {state === 'none'
              ? `No logins are saved for ${serviceLabel}`
              : `No confirmed login for ${serviceLabel}`}
          </strong>
          <p className="mt-1 mb-2 text-text-muted">
            {state === 'none'
              ? 'Add the email and password people use, then choose Confirm login.'
              : 'A login can be used once it is confirmed. Open the logins and choose Confirm login.'}
          </p>
          <Link className="inline-flex min-h-11 items-center" href={vendorAccountsHref(scopedServiceId)}>
            {scopedServiceId
              ? state === 'none' ? 'Add a login' : 'Open logins'
              : 'Choose a service to manage its logins'}
          </Link>
        </div>
      ) : null}
    </>
  );
}
