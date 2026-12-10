import { Badge } from '@/components/ui/badge';
import { formatIsoDate } from '@/lib/utils/dates';
import type { Employee360ProfileDto } from '../api/employees.client';

export interface Employee360HeaderProps {
  readonly profile: Employee360ProfileDto;
}

export function Employee360Header({ profile }: Employee360HeaderProps) {
  const linked = profile.linkedIdentityAccount;

  return (
    <section
      className="eq-panel"
      style={{
        background: 'var(--surface-card)',
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.75rem',
        padding: '1.25rem',
        marginBlockEnd: '1.25rem'
      }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '1rem', flexWrap: 'wrap' }}>
        <div>
          <h1 id="main-heading" tabIndex={-1} style={{ margin: 0 }}>
            {profile.derivedFullName}
          </h1>
          <p style={{ margin: '0.25rem 0 0', color: 'var(--text-muted)' }}>
            <code>{profile.businessId}</code> · {profile.jobTitle} · {profile.departmentName} (
            <code>{profile.departmentBusinessId}</code>)
          </p>
        </div>
        <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
          <Badge variant={profile.status === 'Active' ? 'success' : 'warning'}>
            Employment: {profile.status}
          </Badge>
          {profile.isDepartmentHead ? <Badge variant="accent">Department Head</Badge> : null}
        </div>
      </div>

      <dl
        style={{
          display: 'grid',
          gridTemplateColumns: 'repeat(auto-fit, minmax(13rem, 1fr))',
          gap: '0.875rem',
          marginBlockStart: '1rem',
          marginBlockEnd: 0
        }}
      >
        <div>
          <dt style={{ fontSize: '0.8125rem', color: 'var(--text-muted)' }}>Work Email</dt>
          <dd style={{ margin: '0.2rem 0 0', fontWeight: 600 }}>{profile.workEmail}</dd>
        </div>
        <div>
          <dt style={{ fontSize: '0.8125rem', color: 'var(--text-muted)' }}>Tenure</dt>
          <dd style={{ margin: '0.2rem 0 0' }}>
            {formatIsoDate(profile.startDate)} → {formatIsoDate(profile.endDate)}
          </dd>
        </div>
        <div>
          <dt style={{ fontSize: '0.8125rem', color: 'var(--text-muted)' }}>Linked Platform Identity</dt>
          <dd style={{ margin: '0.2rem 0 0' }}>
            {linked
              ? `${linked.userBusinessId} (${linked.userStatus}, GoogleBound=${String(linked.hasGoogleIdentityBound)})`
              : 'No linked ApplicationUser'}
          </dd>
        </div>
      </dl>
    </section>
  );
}
