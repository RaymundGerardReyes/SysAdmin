import Link from 'next/link';
import { Badge } from '@/components/ui/badge';
import type { RankedSearchHitDto } from '../api/search.client';

export interface RankedSearchResultsProps {
  readonly queryText: string;
  readonly hits: ReadonlyArray<RankedSearchHitDto>;
  readonly onSelectHit?: () => void;
}

export function RankedSearchResults({ queryText, hits, onSelectHit }: RankedSearchResultsProps) {
  if (!queryText.trim()) {
    return (
      <p style={{ color: 'var(--text-muted)', margin: 0 }}>
        Enter an employee name, business ID (`EMP-`, `DEPT-`, `SUB-`, `SVC-`), or vendor account identifier.
      </p>
    );
  }

  if (hits.length === 0) {
    return (
      <p role="status" style={{ color: 'var(--text-muted)', margin: 0 }}>
        No authorized records matched <strong>{queryText}</strong>.
      </p>
    );
  }

  return (
    <ul style={{ listStyle: 'none', padding: 0, margin: 0, display: 'flex', flexDirection: 'column', gap: '0.625rem' }}>
      {hits.map((hit) => (
        <li
          key={`${hit.entityType}-${hit.entityId}`}
          style={{
            border: '1px solid var(--border-subtle)',
            borderRadius: '0.5rem',
            padding: '0.75rem 1rem',
            background: 'var(--surface-card)'
          }}
        >
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', gap: '0.75rem', flexWrap: 'wrap' }}>
            <div>
              <Link
                href={hit.routePath || '/overview'}
                onClick={onSelectHit}
                style={{ fontWeight: 700, textDecoration: 'none' }}
              >
                {hit.title}
              </Link>
              <p style={{ margin: '0.2rem 0 0', fontSize: '0.875rem', color: 'var(--text-muted)' }}>
                <code>{hit.businessId}</code> · {hit.subtitle}
              </p>
            </div>
            <div style={{ display: 'flex', gap: '0.375rem', alignItems: 'center' }}>
              <Badge tone="info">{hit.domainCategory}</Badge>
              <Badge tone="neutral">Tier {String(hit.matchTier)}</Badge>
            </div>
          </div>
        </li>
      ))}
    </ul>
  );
}
