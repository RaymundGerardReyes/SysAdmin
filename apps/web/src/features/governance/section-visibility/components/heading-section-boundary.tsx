'use client';

import type { ReactNode } from 'react';
import { Badge } from '@/components/ui/badge';

export interface HeadingSectionBoundaryProps {
  readonly sectionPath: string;
  readonly headingTitle: string;
  readonly level?: 2 | 3;
  readonly isSelected: boolean;
  readonly onToggleSelect: (sectionPath: string, headingTitle: string) => void;
  readonly children: ReactNode;
}

export function HeadingSectionBoundary({
  sectionPath,
  headingTitle,
  level = 2,
  isSelected,
  onToggleSelect,
  children
}: HeadingSectionBoundaryProps) {
  const checkboxId = `sec-toggle-${sectionPath.replace(/[^a-zA-Z0-9_-]/g, '-')}`;
  const HeadingTag = level === 2 ? 'h2' : 'h3';

  return (
    <div
      style={{
        border: '1px solid var(--border-subtle)',
        borderRadius: '0.75rem',
        padding: '1rem 1.25rem',
        marginBlockEnd: '1rem',
        background: 'var(--surface-card)'
      }}
    >
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '1rem', flexWrap: 'wrap' }}>
        <div style={{ display: 'flex', alignItems: 'center', gap: '0.625rem' }}>
          <input
            id={checkboxId}
            type="checkbox"
            checked={isSelected}
            onChange={() => onToggleSelect(sectionPath, headingTitle)}
          />
          <label htmlFor={checkboxId} style={{ fontWeight: 600 }}>
            Select <code>{sectionPath}</code>
          </label>
        </div>
        <Badge variant={isSelected ? 'warning' : 'neutral'}>
          {isSelected ? 'Queued to Hide' : 'Visible'}
        </Badge>
      </div>
      <HeadingTag style={{ margin: '0.5rem 0' }}>{headingTitle}</HeadingTag>
      <div>{children}</div>
    </div>
  );
}
