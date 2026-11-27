'use client';

import { useState, type FormEvent } from 'react';
import { Dialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { createSubscription } from '../api/subscriptions.client';
import { createSubscriptionSchema } from '../schemas/subscription.schema';

export interface CreateSubscriptionModalProps {
  readonly open: boolean;
  readonly onClose: () => void;
  readonly onCreated: (created: {
    id: string;
    businessId: string;
    serviceId: string;
    planName: string;
    cycle: string;
    expectedAmount: number;
    currencyCode: string;
    verificationStatus: string;
    rowVersion: number;
  }) => void;
}

export function CreateSubscriptionModal({ open, onClose, onCreated }: CreateSubscriptionModalProps) {
  const [businessId, setBusinessId] = useState('');
  const [serviceId, setServiceId] = useState('');
  const [planName, setPlanName] = useState('');
  const [cycle, setCycle] = useState('0');
  const [expectedAmount, setExpectedAmount] = useState('2500');
  const [currencyCode, setCurrencyCode] = useState('PHP');
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setFieldError(null);
    setApiError(null);

    const parsed = createSubscriptionSchema.safeParse({
      businessId,
      serviceId,
      planName,
      cycle: Number(cycle),
      expectedAmount: Number(expectedAmount),
      currencyCode
    });

    if (!parsed.success) {
      setFieldError(parsed.error.issues[0]?.message ?? 'Invalid subscription input.');
      return;
    }

    try {
      const res = await createSubscription(parsed.data);
      onCreated({
        id: res.id,
        businessId: res.businessId,
        serviceId: res.serviceId,
        planName: res.planName,
        cycle: res.cycle,
        expectedAmount: Number(res.expectedAmount ?? parsed.data.expectedAmount),
        currencyCode: res.currencyCode,
        verificationStatus: res.verificationStatus,
        rowVersion: Number(res.rowVersion ?? 1)
      });
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <Dialog
      open={open}
      onClose={onClose}
      title="Register Vendor Subscription"
      description="New subscriptions begin in Unverified due-date state until verified against vendor invoices."
    >
      <UnderstandableErrorSummary error={apiError} />
      <form onSubmit={handleSubmit} noValidate>
        <AccessibleField id="sub-biz-id" label="Subscription ID (SUB-*)" error={fieldError} required>
          {(p) => <Input {...p} name="businessId" disableAutocorrect value={businessId} onChange={(e) => setBusinessId(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="sub-svc-id" label="Service UUID" required>
          {(p) => <Input {...p} name="serviceId" disableAutocorrect value={serviceId} onChange={(e) => setServiceId(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="sub-plan" label="Plan Name" required>
          {(p) => <Input {...p} name="planName" value={planName} onChange={(e) => setPlanName(e.target.value)} required />}
        </AccessibleField>
        <AccessibleField id="sub-cycle" label="Billing Cycle" required>
          {(p) => (
            <Select
              {...p}
              name="cycle"
              value={cycle}
              onChange={(e) => setCycle(e.target.value)}
              options={[
                { value: '0', label: 'Monthly' },
                { value: '1', label: 'Quarterly' },
                { value: '2', label: 'Annual' }
              ]}
            />
          )}
        </AccessibleField>
        <div style={{ display: 'grid', gridTemplateColumns: '2fr 1fr', gap: '0.75rem' }}>
          <AccessibleField id="sub-amt" label="Expected Amount" required>
            {(p) => <Input {...p} name="expectedAmount" inputMode="decimal" value={expectedAmount} onChange={(e) => setExpectedAmount(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="sub-cur" label="Currency" required>
            {(p) => <Input {...p} name="currencyCode" disableAutocorrect value={currencyCode} onChange={(e) => setCurrencyCode(e.target.value)} required />}
          </AccessibleField>
        </div>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose}>Cancel</Button>
          <Button type="submit" variant="primary">Create Subscription</Button>
        </div>
      </form>
    </Dialog>
  );
}
