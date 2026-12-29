'use client';

import { useState } from 'react';
import { DataTable } from '@/components/tables/data-table';
import { FilterToolbar } from '@/components/tables/filter-toolbar';
import { Badge } from '@/components/ui/badge';
import { cn } from '@/lib/utils/cn';
import { guide, PHASES, surfaceTone, textTone, blockText, type Block, type Phase } from './readiness/plan-sections';

const isTable = ({ children, gap }: Block) => Boolean(children?.[0]?.row) && gap === 0;
const hasTable = (block: Block): boolean => isTable(block) || Boolean(block.children?.some(hasTable));

function BlockView({ block, title }: { block: Block; title: string }) {
  const { children, row, gap, px = 0, py = 0 } = block;
  if (children && isTable(block)) {
    const [header, ...body] = children;
    return <DataTable<{ item: Block; index: number }> caption={title} rows={body.map((item, index) => ({ item, index }))}
      getRowKey={({ index }) => String(index)}
      columns={(header.children ?? []).map((column, i) => ({
        key: String(i), header: blockText(column), isRowHeader: i === 0,
        render: ({ item }) => item.children?.[i] ? blockText(item.children[i]) : '—'
      }))} />;
  }
  if (!children) {
    // The section summary already shows this heading.
    if (block.text === title) return null;
    return <span className="eq-plan-text" data-tone={textTone(block)} style={{ fontSize: Math.max(13, block.size ?? 13),
      fontWeight: textTone(block) === 'muted' ? 400 : (block.size ?? 0) >= 18 ? 700 : 550 }}>{block.text}</span>;
  }
  return (
    <div className={cn('eq-plan-block flex flex-col', row && 'gap-3 xl:flex-row',
      row && (hasTable(block) ? 'xl:items-start' : 'xl:items-center'))}
      data-tone={surfaceTone(block)} style={{ gap, padding: py + 'px min(' + px + 'px, 3vw)' }}>
      {children.map((child, i) => (
        <div key={i} className="min-w-0" style={row ? { flexGrow: child.w, flexBasis: 'auto' } : undefined}>
          <BlockView block={child} title={title} />
        </div>
      ))}
    </div>
  );
}

export function ReadinessGuide() {
  const [query, setQuery] = useState('');
  const [phase, setPhase] = useState<Phase | null>(null);
  const needle = query.trim().toLowerCase();
  const matches = guide.filter((item) => item.search.includes(needle) && (!phase || item.phase === phase));
  const groups = PHASES.map((name) => ({ name, items: matches.filter((item) => item.phase === name) }))
    .filter(({ items }) => items.length > 0);
  return (
    <section aria-label="Read-only rehearsal plan" className="grid min-w-0 grid-cols-1 gap-5">
      <div className="eq-panel grid grid-cols-1 gap-4">
        <div>
          <h2>Rehearsal plan</h2>
          <p className="mt-1 text-text-muted">
            These examples are read-only and use dummy data. Live contracts and runs are under Live status &amp; tools.
          </p>
        </div>
        <FilterToolbar searchLabel="Search readiness sections" query={query} onQueryChange={setQuery}
          onReset={() => { setQuery(''); setPhase(null); }} />
        <div role="group" aria-label="Show sections for" className="flex flex-wrap gap-2">
          {[null, ...PHASES].map((name) => (
            <button key={name ?? 'all'} type="button" className="eq-chip" aria-pressed={phase === name}
              onClick={() => setPhase(name)}>{name ?? 'All phases'}</button>
          ))}
        </div>
        <p role="status" className="text-text-muted">
          {matches.length} of {guide.length} sections{matches.length ? '' : ' · Try another search or clear filters.'}
        </p>
      </div>
      {groups.map(({ name, items }) => (
        <div key={name} className="grid min-w-0 grid-cols-1 gap-2.5">
          <h3 className="text-base font-semibold">{name}</h3>
          {items.map(({ index, title, block, status }) => (
            <details className="eq-guide" key={index + ':' + needle} open={Boolean(needle) || index === 4}>
              <summary>
                <span className="eq-guide-number">{String(index + 1).padStart(2, '0')}</span>
                <span className="min-w-0 flex-1">{title}</span>
                {status && <Badge tone={status.tone}>{status.label}</Badge>}
              </summary>
              <div className="eq-guide-body"><BlockView block={block} title={title} /></div>
            </details>
          ))}
        </div>
      ))}
    </section>
  );
}
