'use client';

import { useEffect, useState, type FormEvent } from 'react';
import type { ServiceDto } from '../../services/api/services.client';
import { Dialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { PasswordInput } from '@/components/ui/password-input';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import { translateProblemDetails, type TranslatedUiError } from '@/lib/api/error-translator';
import type { ApiSchema } from '@/types/openapi.generated';
import { createServiceAccount } from '../api/service-accounts.client';
import {
  createServiceAccountSchema,
  type CreateServiceAccountFormValues,
  type SignInMethod
} from '../schemas/service-account.schema';

type FieldErrors = Partial<Record<keyof CreateServiceAccountFormValues, string>>;

const SIGN_IN_METHODS: ReadonlyArray<{ value: SignInMethod; label: string; help: string }> = [
  { value: 'password', label: 'With an email and password', help: 'EduQuest keeps the password encrypted and can send it to employees safely.' },
  { value: 'sso', label: 'With company sign-in (SSO)', help: 'For example “Continue with Google”. There is no password to save.' }
];

export interface CreateServiceAccountModalProps {
  readonly open: boolean;
  readonly service: Pick<ServiceDto, 'id' | 'name' | 'businessId'>;
  readonly onClose: () => void;
  readonly onCreated: (created: ApiSchema<'ServiceAccountCreatedDto'>) => void;
}

export function CreateServiceAccountModal({ open, service, onClose, onCreated }: CreateServiceAccountModalProps) {
  const [accountIdentifier, setAccountIdentifier] = useState('');
  const [displayLabel, setDisplayLabel] = useState('');
  const [isSharedAccount, setIsSharedAccount] = useState(false);
  const [signInMethod, setSignInMethod] = useState<SignInMethod>('password');
  const [password, setPassword] = useState('');
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (open) {
      setFieldErrors({});
      setApiError(null);
    }
  }, [open, service.id]);

  const clearFieldError = (field: keyof CreateServiceAccountFormValues) => {
    setFieldErrors((prev) => (prev[field] ? { ...prev, [field]: undefined } : prev));
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;
    setFieldErrors({});
    setApiError(null);

    const parsed = createServiceAccountSchema.safeParse({
      serviceId: service.id, accountIdentifier, displayLabel, isSharedAccount, signInMethod, password
    });
    if (!parsed.success) {
      const nextErrors: FieldErrors = {};
      for (const issue of parsed.error.issues) {
        const key = issue.path[0] as keyof CreateServiceAccountFormValues | undefined;
        if (key && !nextErrors[key]) nextErrors[key] = issue.message;
      }
      setFieldErrors(nextErrors);
      return;
    }

    setIsSubmitting(true);
    try {
      const created = await createServiceAccount({
        serviceId: parsed.data.serviceId,
        accountIdentifier: parsed.data.accountIdentifier,
        displayLabel: parsed.data.displayLabel,
        isSharedAccount: parsed.data.isSharedAccount,
        password: parsed.data.signInMethod === 'password' ? parsed.data.password : null
      });
      setPassword('');
      onCreated(created);
      window.dispatchEvent(new Event('eduquest:service-accounts-changed'));
      onClose();
    } catch (err) {
      setApiError(err instanceof ApiClientError
        ? err.translated
        : translateProblemDetails({ detail: 'The login could not be saved. Check your connection and try again.' }, 500));
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <Dialog open={open} onClose={onClose} title={`Add a login for ${service.name}`}
      description={`Save the details people use to sign in to ${service.name} (${service.businessId}).`}>
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit} noValidate autoComplete="off">
        {fieldErrors.serviceId && <p role="alert">{fieldErrors.serviceId}</p>}
        <AccessibleField id="sa-ident" label="Email address or username" hint={`What you type to sign in to ${service.name}.`}
          error={fieldErrors.accountIdentifier} required>
          {(p) => (
            <Input {...p} name="accountIdentifier" disableAutocorrect autoComplete="off" placeholder="team@eduquestph.com"
              value={accountIdentifier} onChange={(e) => {
                setAccountIdentifier(e.target.value);
                clearFieldError('accountIdentifier');
              }} />
          )}
        </AccessibleField>

        <fieldset className="mb-4">
          <legend className="mb-2 font-semibold">How do people sign in?</legend>
          <div className="grid gap-2">
            {SIGN_IN_METHODS.map(({ value, label, help }) => (
              <label key={value} className="flex min-h-11 cursor-pointer items-start gap-3 rounded-lg border border-border-subtle p-3 has-checked:border-brand-accent">
                <input type="radio" name="signInMethod" className="mt-1" value={value} checked={signInMethod === value}
                  onChange={() => {
                    setSignInMethod(value);
                    clearFieldError('password');
                  }} />
                <span>
                  <span className="block text-sm font-semibold">{label}</span>
                  <span className="block text-xs text-text-muted">{help}</span>
                </span>
              </label>
            ))}
          </div>
        </fieldset>

        {signInMethod === 'password' && (
          <AccessibleField id="sa-password" label="Password" error={fieldErrors.password} required>
            {(p) => (
              <PasswordInput {...p} name="servicePassword" value={password} onChange={(e) => {
                setPassword(e.target.value);
                clearFieldError('password');
              }} />
            )}
          </AccessibleField>
        )}

        <AccessibleField id="sa-label" label="Name for this login" hint="A short name you will recognise, such as “Design team”."
          error={fieldErrors.displayLabel} required>
          {(p) => (
            <Input {...p} name="displayLabel" autoComplete="off" value={displayLabel} onChange={(e) => {
              setDisplayLabel(e.target.value);
              clearFieldError('displayLabel');
            }} />
          )}
        </AccessibleField>
        <label className="mb-4 flex min-h-11 items-center gap-2 text-sm">
          <input id="sa-shared" type="checkbox" checked={isSharedAccount} onChange={(e) => setIsSharedAccount(e.target.checked)} />
          Several people share this login
        </label>
        <div className="flex justify-end gap-3">
          <Button type="button" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>{isSubmitting ? 'Saving…' : 'Save login'}</Button>
        </div>
      </form>
    </Dialog>
  );
}
