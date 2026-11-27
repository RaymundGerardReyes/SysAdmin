import { fireEvent, render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { VersionDiffViewer } from '@/features/governance/audit/components/version-diff-viewer';

describe('VersionDiffViewer', () => {
  it('disables ProtectedImmutable and Unchanged fields while allowing Restorable toggles', () => {
    const onToggle = vi.fn();

    render(
      <VersionDiffViewer
        entityType="Department"
        targetVersionNumber={2}
        currentLiveRowVersion={4}
        selectedFields={['name']}
        onToggleField={onToggle}
        diffs={[
          {
            fieldName: 'businessId',
            targetValueJson: '"DEPT-ENG"',
            currentLiveValueJson: '"DEPT-ENG"',
            statusLabel: 'ProtectedImmutable'
          },
          {
            fieldName: 'name',
            targetValueJson: '"Engineering"',
            currentLiveValueJson: '"Platform Eng"',
            statusLabel: 'Restorable'
          },
          {
            fieldName: 'description',
            targetValueJson: '"Core"',
            currentLiveValueJson: '"Modified Live"',
            statusLabel: 'ConflictModifiedSinceTarget'
          }
        ]}
      />
    );

    expect(screen.getByLabelText('businessId')).toBeDisabled();
    expect(screen.getByLabelText('name')).not.toBeDisabled();
    expect(screen.getByText('ConflictModifiedSinceTarget')).toBeInTheDocument();

    fireEvent.click(screen.getByLabelText('description'));
    expect(onToggle).toHaveBeenCalledWith('description');
  });
});
