import type { HeadingSectionSelection } from '@/types/section-visibility.types';

export interface NormalizedSectionPlan {
  readonly normalizedRoots: ReadonlyArray<HeadingSectionSelection>;
  readonly collapsedDescendants: ReadonlyArray<HeadingSectionSelection>;
  readonly cascadedPaths: ReadonlyArray<string>;
}

function normalizePath(path: string): string {
  return path.trim().replace(/^\/+|\/+$/g, '');
}

export function isDescendantPath(candidateChild: string, candidateAncestor: string): boolean {
  const child = normalizePath(candidateChild);
  const ancestor = normalizePath(candidateAncestor);
  if (!child || !ancestor || child === ancestor) return false;
  return child.startsWith(`${ancestor}.`) || child.startsWith(`${ancestor}/`);
}

/**
 * Normalizes multi-heading selections by deduplicating paths, ordering shallowest-first,
 * collapsing redundant child selections under selected parents, and enumerating cascaded descendants.
 */
export function normalizeHeadingSelections(
  selections: ReadonlyArray<HeadingSectionSelection>,
  allDocumentPaths: ReadonlyArray<string> = []
): NormalizedSectionPlan {
  const byPath = new Map<string, HeadingSectionSelection>();
  for (const item of selections) {
    const cleanPath = normalizePath(item.sectionPath);
    if (cleanPath && !byPath.has(cleanPath)) {
      byPath.set(cleanPath, { sectionPath: cleanPath, headingTitle: item.headingTitle.trim() });
    }
  }

  const sorted = [...byPath.values()].sort((a, b) => {
    const depthDiff = a.sectionPath.split(/[./]/).length - b.sectionPath.split(/[./]/).length;
    return depthDiff !== 0 ? depthDiff : a.sectionPath.localeCompare(b.sectionPath);
  });

  const roots: HeadingSectionSelection[] = [];
  const collapsed: HeadingSectionSelection[] = [];

  for (const item of sorted) {
    if (roots.some((r) => isDescendantPath(item.sectionPath, r.sectionPath))) {
      collapsed.push(item);
    } else {
      roots.push(item);
    }
  }

  const cascadedSet = new Set<string>(collapsed.map((c) => c.sectionPath));
  for (const docPath of allDocumentPaths) {
    const cleanDoc = normalizePath(docPath);
    if (roots.some((r) => isDescendantPath(cleanDoc, r.sectionPath))) {
      cascadedSet.add(cleanDoc);
    }
  }

  return {
    normalizedRoots: roots,
    collapsedDescendants: collapsed,
    cascadedPaths: [...cascadedSet].sort()
  };
}

export function canRestoreSectionPath(
  targetSectionPath: string,
  currentlyHiddenPaths: ReadonlyArray<string>
): { allowed: boolean; blockingParentPath: string | null } {
  const cleanTarget = normalizePath(targetSectionPath);
  for (const hidden of currentlyHiddenPaths) {
    const cleanHidden = normalizePath(hidden);
    if (isDescendantPath(cleanTarget, cleanHidden)) {
      return { allowed: false, blockingParentPath: cleanHidden };
    }
  }
  return { allowed: true, blockingParentPath: null };
}
