import { describe, expect, it } from 'vitest';
import {
  canRestoreSectionPath,
  normalizeHeadingSelections
} from '@/features/governance/section-visibility/schemas/multi-selection-normalizer';

describe('multi-selection-normalizer', () => {
  it('deduplicates selections, collapses nested children under selected parents, and lists cascaded paths', () => {
    const plan = normalizeHeadingSelections(
      [
        { sectionPath: 'sec-1.1', headingTitle: 'Child 1.1' },
        { sectionPath: 'sec-1', headingTitle: 'Root 1' },
        { sectionPath: 'sec-1', headingTitle: 'Root 1 Duplicate' },
        { sectionPath: 'sec-2', headingTitle: 'Root 2' }
      ],
      ['sec-1', 'sec-1.1', 'sec-1.2', 'sec-2']
    );

    expect(plan.normalizedRoots.map((r) => r.sectionPath)).toEqual(['sec-1', 'sec-2']);
    expect(plan.collapsedDescendants.map((c) => c.sectionPath)).toEqual(['sec-1.1']);
    expect(plan.cascadedPaths).toEqual(['sec-1.1', 'sec-1.2']);
  });

  it('blocks restoring a child section while its parent section remains hidden', () => {
    expect(canRestoreSectionPath('sec-1.1', ['sec-1', 'sec-1.1'])).toEqual({
      allowed: false,
      blockingParentPath: 'sec-1'
    });
    expect(canRestoreSectionPath('sec-1', ['sec-1', 'sec-1.1'])).toEqual({
      allowed: true,
      blockingParentPath: null
    });
  });
});
