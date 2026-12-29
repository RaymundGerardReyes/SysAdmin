'use client';

import { useEffect, useMemo, useState, type FormEvent } from 'react';
import { Dialog } from '@/components/ui/dialog';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { EntityCombobox, type EntityComboboxOption } from '@/components/ui/entity-combobox';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { listServices, type ServiceDto } from '@/features/access/services/api/services.client';
import { createSubscription } from '../api/subscriptions.client';
import { createSubscriptionSchema } from '../schemas/subscription.schema';

export interface CreatedSubscriptionItem {
  readonly id: string;
  readonly businessId: string;
  readonly serviceId: string;
  readonly serviceName: string;
  readonly planName: string;
  readonly cycle: string;
  readonly expectedAmount: number;
  readonly currencyCode: string;
  readonly verificationStatus: string;
  readonly rowVersion: number;
  readonly createdByActorId: string;
  readonly createdByDisplayName: string;
  readonly createdAtUtc: string | null;
}

export interface CreateSubscriptionModalProps {
  readonly open: boolean;
  readonly onClose: () => void;
  readonly onCreated: (sub: CreatedSubscriptionItem) => void;
}

const BILLING_CYCLE_OPTIONS = [
  { value: '1', label: 'Monthly' },
  { value: '2', label: 'Quarterly' },
  { value: '3', label: 'Annual' },
  { value: '4', label: 'One-Time' }
];

export function CreateSubscriptionModal({ open, onClose, onCreated }: CreateSubscriptionModalProps) {
  const [services, setServices] = useState<ReadonlyArray<ServiceDto>>([]);
  const [loadingServices, setLoadingServices] = useState(false);
  const [serviceId, setServiceId] = useState('');
  const [planName, setPlanName] = useState('');
  const [cycle, setCycle] = useState('1');
  const [expectedAmount, setExpectedAmount] = useState('');
  const [currencyCode, setCurrencyCode] = useState('PHP');
  const [fieldError, setFieldError] = useState<string | null>(null);
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  useEffect(() => {
    if (!open) return;
    let cancelled = false;
    setLoadingServices(true);
    listServices()
      .then((page) => {
        if (!cancelled) setServices(page.items ?? []);
      })
      .catch(() => {
        if (!cancelled) setServices([]);
      })
      .finally(() => {
        if (!cancelled) setLoadingServices(false);
      });
    return () => {
      cancelled = true;
    };
  }, [open]);

  const serviceOptions = useMemo<ReadonlyArray<EntityComboboxOption>>(
    () =>
      services.map((svc) => ({
        value: svc.id,
        label: svc.name,
        code: svc.businessId,
        subtitle: `${svc.category} · UUIDv7: ${svc.id}`,
        badge: svc.status,
        searchKeywords: `${svc.name} ${svc.businessId} ${svc.category} ${svc.id}`
      })),
    [services]
  );

  const selectedService = useMemo(
    () => services.find((s) => s.id === serviceId) ?? null,
    [services, serviceId]
  );

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (isSubmitting) return;
    setFieldError(null);
    setApiError(null);

    const parsed = createSubscriptionSchema.safeParse({
      serviceId,
      planName,
      cycle: Number(cycle),
      expectedAmount: expectedAmount.trim() ? Number(expectedAmount) : undefined,
      currencyCode
    });

    if (!parsed.success) {
      setFieldError(parsed.error.issues[0]?.message ?? 'Invalid subscription input.');
      return;
    }

    setIsSubmitting(true);
    try {
      const res = await createSubscription({
        businessId: null,
        ...parsed.data
      });
      onCreated({
        id: res.id,
        businessId: res.businessId,
        serviceId: res.serviceId,
        serviceName: selectedService?.name ?? 'Catalog Service',
        planName: res.planName,
        cycle: res.cycle,
        expectedAmount: Number(res.expectedAmount ?? parsed.data.expectedAmount),
        currencyCode: res.currencyCode,
        verificationStatus: res.verificationStatus,
        rowVersion: Number(res.rowVersion ?? 1),
        createdByActorId: res.createdByActorId ?? '',
        createdByDisplayName: res.createdByDisplayName ?? res.createdByActorId ?? '',
        createdAtUtc: res.createdAtUtc ?? null
      });
      setServiceId('');
      setPlanName('');
      onClose();
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    } finally {
      setIsSubmitting(false);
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
      <div
        style={{
          padding: '0.625rem 0.75rem',
          borderRadius: '0.5rem',
          background: 'var(--surface-muted)',
          border: '1px solid var(--border-subtle)',
          marginBlockEnd: '1rem',
          fontSize: '0.8125rem'
        }}
      >
        <strong>Subscription ID:</strong> Auto-assigned sequentially (<code>SUB-00001+</code>, immutable &amp; never reused).
      </div>
      <form onSubmit={handleSubmit} noValidate>
        <AccessibleField
          id="sub-svc-id"
          label="Catalog Service (Immutable UUIDv7)"
          hint="Select a service by name or SVC ID; its immutable UUIDv7 is bound automatically."
          error={fieldError}
          required
        >
          {(p) => (
            <EntityCombobox
              {...p}
              name="serviceId"
              value={serviceId}
              options={serviceOptions}
              loading={loadingServices}
              loadingLabel="Loading catalog services..."
              emptyLabel="No catalog services found. Register a service first."
              placeholder="Search service (e.g., ChatGPT, Microsoft 365, SVC-00001)..."
              onChange={(nextId) => {
                setServiceId(nextId);
                if (fieldError) setFieldError(null);
              }}
            />
          )}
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
              options={BILLING_CYCLE_OPTIONS}
            />
          )}
        </AccessibleField>
        <div style={{ display: 'grid', gridTemplateColumns: '2fr 1fr', gap: '0.75rem' }}>
          <AccessibleField id="sub-amt" label="Expected Amount" required>
            {(p) => <Input {...p} name="expectedAmount" inputMode="decimal" value={expectedAmount} onChange={(e) => setExpectedAmount(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="sub-ccy" label="Currency" required>
            {(p) => <Input {...p} name="currencyCode" disableAutocorrect value={currencyCode} onChange={(e) => setCurrencyCode(e.target.value.toUpperCase())} required />}
          </AccessibleField>
        </div>
        <div style={{ display: 'flex', justifyContent: 'flex-end', gap: '0.75rem' }}>
          <Button type="button" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
          <Button type="submit" variant="primary" disabled={isSubmitting}>
            {isSubmitting ? 'Registering...' : 'Register Subscription'}
          </Button>
        </div>
      </form>
    </Dialog>
  );
}
