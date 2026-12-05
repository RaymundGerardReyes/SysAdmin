'use client';

import { useState, type FormEvent } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { AccessibleField } from '@/components/forms/accessible-field';
import { UnderstandableErrorSummary } from '@/components/forms/understandable-error-summary';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { Select } from '@/components/ui/select';
import { ApiClientError } from '@/lib/api/browser-client';
import type { TranslatedUiError } from '@/lib/api/error-translator';
import { NOTIFICATION_SEVERITY_OPTIONS, NOTIFICATION_TRIGGER_OPTIONS } from '@/lib/enums';
import { upsertNotificationRule, type NotificationRuleDto } from '../../api/notifications.client';

export interface NotificationRuleEditorProps {
  readonly initialRules: ReadonlyArray<NotificationRuleDto>;
}

export function NotificationRuleEditor({ initialRules }: NotificationRuleEditorProps) {
  const [rules, setRules] = useState<ReadonlyArray<NotificationRuleDto>>(initialRules);
  const [code, setCode] = useState('BILLING_DUE_7D');
  const [name, setName] = useState('Subscription Due Within 7 Days');
  const [leadDays, setLeadDays] = useState('7');
  const [triggerType, setTriggerType] = useState('4');
  const [severity, setSeverity] = useState('2');
  const [targetRole, setTargetRole] = useState('Finance');
  const [apiError, setApiError] = useState<TranslatedUiError | null>(null);

  const handleSave = async (e: FormEvent) => {
    e.preventDefault();
    setApiError(null);
    try {
      const existing = rules.find((r) => r.code === code.trim().toUpperCase());
      const saved = await upsertNotificationRule({
        code: code.trim().toUpperCase(),
        name: name.trim(),
        triggerType: Number(triggerType),
        leadDays: Number(leadDays) || 0,
        severity: Number(severity),
        targetRoleOrScope: targetRole.trim(),
        isEnabled: true,
        description: null,
        expectedRowVersion: existing ? Number(existing.rowVersion ?? 1) : null
      });
      setRules((prev) => {
        const idx = prev.findIndex((r) => r.id === saved.id);
        return idx >= 0 ? prev.map((r) => (r.id === saved.id ? saved : r)) : [saved, ...prev];
      });
    } catch (err) {
      if (err instanceof ApiClientError) setApiError(err.translated);
    }
  };

  return (
    <div>
      <form
        onSubmit={handleSave}
        aria-labelledby="rule-editor-heading"
        style={{
          background: 'var(--surface-card)',
          border: '1px solid var(--border-subtle)',
          borderRadius: '0.75rem',
          padding: '1.25rem',
          marginBlockEnd: '1.5rem'
        }}
      >
        <h2 id="rule-editor-heading" style={{ margin: '0 0 1rem', fontSize: '1.125rem' }}>
          Configure Alert Rule
        </h2>
        <UnderstandableErrorSummary error={apiError} />
        <div style={{ display: 'grid', gridTemplateColumns: 'repeat(auto-fit, minmax(12rem, 1fr))', gap: '0 1rem' }}>
          <AccessibleField id="rule-code" label="Rule Code" required>
            {(p) => <Input {...p} name="code" disableAutocorrect value={code} onChange={(e) => setCode(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="rule-name" label="Rule Name" required>
            {(p) => <Input {...p} name="name" value={name} onChange={(e) => setName(e.target.value)} required />}
          </AccessibleField>
          <AccessibleField id="rule-trigger" label="Trigger Type" required>
            {(p) => (
              <Select {...p} name="triggerType" value={triggerType} onChange={(e) => setTriggerType(e.target.value)} options={[...NOTIFICATION_TRIGGER_OPTIONS]} />
            )}
          </AccessibleField>
          <AccessibleField id="rule-lead" label="Lead Days">
            {(p) => <Input {...p} name="leadDays" inputMode="numeric" value={leadDays} onChange={(e) => setLeadDays(e.target.value)} />}
          </AccessibleField>
          <AccessibleField id="rule-sev" label="Severity" required>
            {(p) => (
              <Select
                {...p}
                name="severity"
                value={severity}
                onChange={(e) => setSeverity(e.target.value)}
                options={[...NOTIFICATION_SEVERITY_OPTIONS]}
              />
            )}
          </AccessibleField>
          <AccessibleField id="rule-scope" label="Recipient Role / Scope" required>
            {(p) => <Input {...p} name="targetRole" value={targetRole} onChange={(e) => setTargetRole(e.target.value)} required />}
          </AccessibleField>
        </div>
        <Button type="submit" variant="primary">
          Save Notification Rule
        </Button>
      </form>

      <DataTable
        caption="Configured Operational Notification Rules"
        rows={rules}
        getRowKey={(r) => r.id}
        columns={[
          { key: 'code', header: 'Rule Code', isRowHeader: true, render: (r) => <code>{r.code}</code> },
          { key: 'name', header: 'Name', render: (r) => r.name },
          { key: 'scope', header: 'Target Scope', render: (r) => r.targetRoleOrScope },
          { key: 'lead', header: 'Lead Days', align: 'end', render: (r) => String(r.leadDays ?? '—') },
          {
            key: 'enabled',
            header: 'State',
            render: (r) => <Badge tone={r.isEnabled ? 'success' : 'neutral'}>{r.isEnabled ? 'Enabled' : 'Disabled'}</Badge>
          }
        ]}
      />
    </div>
  );
}
