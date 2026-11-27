'use client';

import { useState } from 'react';
import { Button } from '@/components/ui/button';
import { Badge } from '@/components/ui/badge';
import { HeadingSectionBoundary } from './heading-section-boundary';
import { HideSectionImpactModal } from './hide-section-impact-modal';
import { RestoreSectionPlacementModal } from './restore-section-placement-modal';
import {
  canRestoreSectionPath,
  normalizeHeadingSelections
} from '../schemas/multi-selection-normalizer';
import {
  hideHeadingSections,
  restoreHeadingSection,
  type HiddenSectionDto
} from '../api/section-visibility.client';
import type { HeadingSectionSelection } from '@/types/section-visibility.types';

export interface DocumentOutlineItem {
  readonly sectionPath: string;
  readonly headingTitle: string;
  readonly level: 2 | 3;
  readonly summary: string;
}

export interface HiddenSectionsDrawerProps {
  readonly documentKey: string;
  readonly outline: ReadonlyArray<DocumentOutlineItem>;
  readonly initialHidden: ReadonlyArray<HiddenSectionDto>;
}

export function HiddenSectionsDrawer({
  documentKey,
  outline,
  initialHidden
}: HiddenSectionsDrawerProps) {
  const [hiddenItems, setHiddenItems] = useState<ReadonlyArray<HiddenSectionDto>>(initialHidden);
  const [selections, setSelections] = useState<HeadingSectionSelection[]>([]);
  const [isHideModalOpen, setIsHideModalOpen] = useState(false);
  const [restoreTarget, setRestoreTarget] = useState<string | null>(null);

  const hiddenPaths = hiddenItems.map((h) => h.sectionPath);
  const visibleOutline = outline.filter((item) => {
    const check = canRestoreSectionPath(item.sectionPath, hiddenPaths);
    return !hiddenPaths.includes(item.sectionPath) && check.allowed;
  });

  const plan = normalizeHeadingSelections(
    selections,
    outline.map((o) => o.sectionPath)
  );

  const toggleSelect = (sectionPath: string, headingTitle: string) => {
    setSelections((prev) =>
      prev.some((s) => s.sectionPath === sectionPath)
        ? prev.filter((s) => s.sectionPath !== sectionPath)
        : [...prev, { sectionPath, headingTitle }]
    );
  };

  const handleConfirmHide = async (auditReason: string) => {
    const res = await hideHeadingSections({
      documentKey,
      selections: plan.normalizedRoots,
      auditReason
    });
    const newlyHiddenPaths = [...res.normalizedRootHiddenPaths, ...res.cascadedDescendantPaths];
    const additions: HiddenSectionDto[] = newlyHiddenPaths
      .filter((p) => !hiddenPaths.includes(p))
      .map((p) => ({
        id: `hid-${p}`,
        documentKey,
        sectionPath: p,
        headingTitle: outline.find((o) => o.sectionPath === p)?.headingTitle ?? p,
        hiddenReason: auditReason,
        hiddenByActorId: 'current-admin',
        hiddenAtUtc: new Date().toISOString(),
        rowVersion: 1
      }));
    setHiddenItems((prev) => [...prev, ...additions]);
    setSelections([]);
  };

  const handleConfirmRestore = async (sectionPath: string, auditReason: string) => {
    await restoreHeadingSection({ documentKey, sectionPath, auditReason });
    setHiddenItems((prev) => prev.filter((h) => h.sectionPath !== sectionPath));
  };

  const restoreCheck = restoreTarget
    ? canRestoreSectionPath(restoreTarget, hiddenPaths)
    : { allowed: true, blockingParentPath: null };

  return (
    <div style={{ display: 'grid', gridTemplateColumns: 'minmax(0, 2fr) minmax(18rem, 1fr)', gap: '1.5rem' }}>
      <div>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBlockEnd: '1rem' }}>
          <span style={{ fontWeight: 600 }}>Selected Headings: {selections.length}</span>
          <Button
            type="button"
            variant="danger"
            onClick={() => setIsHideModalOpen(true)}
            disabled={selections.length === 0}
          >
            Hide Selected ({plan.normalizedRoots.length} Root)
          </Button>
        </div>

        {visibleOutline.map((sec) => (
          <HeadingSectionBoundary
            key={sec.sectionPath}
            sectionPath={sec.sectionPath}
            headingTitle={sec.headingTitle}
            level={sec.level}
            isSelected={selections.some((s) => s.sectionPath === sec.sectionPath)}
            onToggleSelect={toggleSelect}
          >
            <p style={{ margin: 0, color: 'var(--text-muted)' }}>{sec.summary}</p>
          </HeadingSectionBoundary>
        ))}
      </div>

      <aside
        aria-label="Hidden sections drawer"
        style={{
          border: '1px solid var(--border-subtle)',
          borderRadius: '0.75rem',
          padding: '1.25rem',
          background: 'var(--surface-card)',
          alignSelf: 'start'
        }}
      >
        <h2 style={{ margin: '0 0 0.75rem', fontSize: '1.125rem' }}>
          Hidden Sections ({hiddenItems.length})
        </h2>
        {hiddenItems.length === 0 ? (
          <p style={{ color: 'var(--text-muted)', margin: 0 }}>No hidden heading sections.</p>
        ) : (
          <ul style={{ listStyle: 'none', padding: 0, margin: 0, display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
            {hiddenItems.map((item) => {
              const check = canRestoreSectionPath(item.sectionPath, hiddenPaths);
              return (
                <li
                  key={item.sectionPath}
                  style={{
                    border: '1px solid var(--border-subtle)',
                    borderRadius: '0.5rem',
                    padding: '0.75rem'
                  }}
                >
                  <div style={{ display: 'flex', justifyContent: 'space-between', gap: '0.5rem', alignItems: 'center' }}>
                    <strong>{item.headingTitle}</strong>
                    <Badge variant={check.allowed ? 'warning' : 'danger'}>
                      {check.allowed ? 'Restorable' : `Blocked by ${check.blockingParentPath}`}
                    </Badge>
                  </div>
                  <p style={{ margin: '0.25rem 0 0.5rem', fontSize: '0.8125rem', color: 'var(--text-muted)' }}>
                    Path: <code>{item.sectionPath}</code>
                  </p>
                  <Button
                    type="button"
                    aria-label={`Restore section ${item.sectionPath}`}
                    onClick={() => setRestoreTarget(item.sectionPath)}
                  >
                    Restore…
                  </Button>
                </li>
              );
            })}
          </ul>
        )}
      </aside>

      <HideSectionImpactModal
        open={isHideModalOpen}
        plan={plan}
        onClose={() => setIsHideModalOpen(false)}
        onConfirmHide={handleConfirmHide}
      />

      <RestoreSectionPlacementModal
        open={restoreTarget !== null}
        sectionPath={restoreTarget}
        blockingParentPath={restoreCheck.blockingParentPath}
        onClose={() => setRestoreTarget(null)}
        onConfirmRestore={handleConfirmRestore}
      />
    </div>
  );
}
