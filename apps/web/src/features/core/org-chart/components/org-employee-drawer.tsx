'use client';

import Link from 'next/link';
import { Badge } from '@/components/ui/badge';
import { Button } from '@/components/ui/button';
import type { OrgChartRecord } from '../types/org-chart.types';

interface OrgEmployeeDrawerProps {
  readonly record: OrgChartRecord;
  readonly parentRecord: OrgChartRecord | null;
  readonly directReportCount: number;
  readonly totalDescendantCount: number;
  readonly onClose: () => void;
  readonly onSelectNode: (nodeId: string) => void;
}

export function OrgEmployeeDrawer({
  record,
  parentRecord,
  directReportCount,
  totalDescendantCount,
  onClose,
  onSelectNode
}: OrgEmployeeDrawerProps) {
  const tone =
    record.status === 'Active'
      ? 'success'
      : record.status === 'Probationary' || record.status === 'OnLeave'
        ? 'warning'
        : 'danger';

  return (
    <aside className="eq-org-drawer" aria-label={`Details for ${record.displayName}`}>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '0.5rem' }}>
        <div style={{ minInlineSize: 0 }}>
          <div style={{ fontSize: '0.72rem', fontWeight: 700, color: 'var(--text-muted)' }}>
            <code>{record.businessId}</code>
          </div>
          <h3 style={{ margin: '0.15rem 0 0', fontSize: '1rem' }}>{record.displayName}</h3>
          <p style={{ margin: '0.15rem 0 0', fontSize: '0.82rem', color: 'var(--text-muted)' }}>
            {record.subtitle}
          </p>
        </div>
        <Button type="button" aria-label="Close details panel" onClick={onClose}>
          Close
        </Button>
      </div>

      <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.4rem', marginBlock: '0.75rem' }}>
        <Badge tone={tone}>{record.status}</Badge>
        {record.isDepartmentHead ? <Badge tone="info">Department Head</Badge> : null}
        {record.kind === 'department' ? <Badge tone="warning">Unheaded Unit</Badge> : null}
      </div>

      <dl style={{ margin: 0, display: 'grid', gap: '0.5rem', fontSize: '0.82rem' }}>
        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.72rem' }}>Department</dt>
          <dd style={{ margin: 0, fontWeight: 600 }}>
            <Link href={`/core/departments/${encodeURIComponent(record.departmentId)}`}>
              {record.departmentName}
            </Link>
          </dd>
        </div>

        {record.workEmail ? (
          <div>
            <dt style={{ color: 'var(--text-muted)', fontSize: '0.72rem' }}>Work Email</dt>
            <dd style={{ margin: 0, wordBreak: 'break-all' }}>{record.workEmail}</dd>
          </div>
        ) : null}

        {parentRecord ? (
          <div>
            <dt style={{ color: 'var(--text-muted)', fontSize: '0.72rem' }}>Reports To</dt>
            <dd style={{ margin: 0 }}>
              <button
                type="button"
                onClick={() => onSelectNode(parentRecord.id)}
                style={{
                  background: 'none',
                  border: 'none',
                  padding: 0,
                  color: 'var(--brand-accent)',
                  font: 'inherit',
                  fontWeight: 600,
                  cursor: 'pointer',
                  textDecoration: 'underline'
                }}
              >
                {parentRecord.displayName} ({parentRecord.subtitle})
              </button>
            </dd>
          </div>
        ) : null}

        <div>
          <dt style={{ color: 'var(--text-muted)', fontSize: '0.72rem' }}>Span of Control</dt>
          <dd style={{ margin: 0 }}>
            <strong>{directReportCount}</strong> direct · <strong>{totalDescendantCount}</strong> total in branch
          </dd>
        </div>
      </dl>

      <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap', marginBlockStart: '0.95rem' }}>
        {record.kind === 'employee' ? (
          <Link
            href={`/core/employees/${encodeURIComponent(record.entityId)}`}
            className="eq-btn eq-btn-primary"
            style={{ textDecoration: 'none', inlineSize: '100%' }}
          >
            Open Employee 360 Profile
          </Link>
        ) : (
          <Link
            href={`/core/departments/${encodeURIComponent(record.entityId)}`}
            className="eq-btn eq-btn-primary"
            style={{ textDecoration: 'none', inlineSize: '100%' }}
          >
            Assign Department Head
          </Link>
        )}
      </div>
    </aside>
  );
}
