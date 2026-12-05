'use client';

import { DataTable } from '@/components/tables/data-table';
import { Badge } from '@/components/ui/badge';

export interface DiffFieldViewModel {
  readonly fieldName: string;
  readonly targetValueJson: string | null;
  readonly currentLiveValueJson: string | null;
  readonly statusLabel: 'Unchanged' | 'Restorable' | 'ConflictModifiedSinceTarget' | 'MissingInTargetVersion' | 'ProtectedImmutable';
}

export interface VersionDiffViewerProps {
  readonly entityType: string;
  readonly targetVersionNumber: number;
  readonly currentLiveRowVersion: number;
  readonly diffs: ReadonlyArray<DiffFieldViewModel>;
  readonly selectedFields: ReadonlyArray<string>;
  readonly onToggleField: (fieldName: string) => void;
}

export function VersionDiffViewer({
  entityType,
  targetVersionNumber,
  currentLiveRowVersion,
  diffs,
  selectedFields,
  onToggleField
}: VersionDiffViewerProps) {
  return (
    <div>
      <p style={{ marginBlockStart: 0, color: 'var(--text-muted)' }}>
        Comparing <strong>{entityType}</strong> snapshot <code>v{targetVersionNumber}</code> against live rowVersion{' '}
        <code>v{currentLiveRowVersion}</code>.
      </p>
      <DataTable
        caption={`Field-level diff for ${entityType} version ${targetVersionNumber}`}
        rows={diffs}
        getRowKey={(d) => d.fieldName}
        columns={[
          {
            key: 'select',
            header: 'Restore?',
            isRowHeader: true,
            render: (d) => {
              const disabled = d.statusLabel === 'ProtectedImmutable' || d.statusLabel === 'MissingInTargetVersion' || d.statusLabel === 'Unchanged';
              const checked = selectedFields.includes(d.fieldName);
              const checkboxId = `restore-field-${d.fieldName}`;
              return (
                <span style={{ display: 'inline-flex', alignItems: 'center', gap: '0.5rem' }}>
                  <input
                    id={checkboxId}
                    type="checkbox"
                    checked={checked}
                    disabled={disabled}
                    onChange={() => onToggleField(d.fieldName)}
                  />
                  <label htmlFor={checkboxId}>{d.fieldName}</label>
                </span>
              );
            }
          },
          { key: 'target', header: 'Historical Value', render: (d) => <code>{d.targetValueJson ?? 'null'}</code> },
          { key: 'live', header: 'Current Live Value', render: (d) => <code>{d.currentLiveValueJson ?? 'null'}</code> },
          {
            key: 'status',
            header: 'Conflict Analysis',
            render: (d) => {
              const variant =
                d.statusLabel === 'ConflictModifiedSinceTarget'
                  ? 'danger'
                  : d.statusLabel === 'Restorable'
                    ? 'accent'
                    : 'neutral';
              return <Badge variant={variant}>{d.statusLabel}</Badge>;
            }
          }
        ]}
      />
    </div>
  );
}
