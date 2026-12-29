import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { SafeFieldRestoreWizard } from '@/features/governance/restore/components/safe-field-restore-wizard';

describe('SafeFieldRestoreWizard integration', () => {
  it('enforces conflict acknowledgement and mandatory audit reason before executing field restore', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: async () => ({
          entityType: 'Department',
          entityId: 'dept-1',
          restoredFromVersionId: '11111111-1111-4111-8111-111111111111',
          restoredFields: ['name', 'description'],
          restoredAtUtc: '2026-11-27T00:00:00Z'
        })
      })
    );

    render(
      <SafeFieldRestoreWizard
        entityType="Department"
        entityId="dept-1"
        targetVersionId="11111111-1111-4111-8111-111111111111"
        targetVersionNumber={1}
        currentLiveRowVersion={3}
        currentLiveSnapshotJson='{"name":"Drifted"}'
        diffs={[
          {
            fieldName: 'name',
            targetValueJson: '"Original Name"',
            currentLiveValueJson: '"Drifted"',
            statusLabel: 'Restorable'
          },
          {
            fieldName: 'description',
            targetValueJson: '"Original Desc"',
            currentLiveValueJson: '"Concurrent Edit"',
            statusLabel: 'ConflictModifiedSinceTarget'
          }
        ]}
      />
    );

    expect(screen.getByLabelText('name')).not.toBeChecked();
    fireEvent.click(screen.getByLabelText('name'));
    fireEvent.click(screen.getByLabelText('description'));
    fireEvent.click(screen.getByRole('button', { name: /Review Conflicts & Reason/i }));

    fireEvent.change(screen.getByLabelText(/Review reference/i), { target: { value: 'HR-27' } });
    fireEvent.change(screen.getByLabelText(/Type RESTORE SELECTED FIELDS/i), { target: { value: 'RESTORE SELECTED FIELDS' } });
    fireEvent.change(screen.getByLabelText(/Mandatory Audit Reason/i), {
      target: { value: 'Revert accidental rename approved by Governance.' }
    });
    fireEvent.click(screen.getByRole('button', { name: /Execute Safe Field Restore/i }));

    expect(await screen.findByText(/Acknowledge live field conflicts/i)).toBeInTheDocument();

    fireEvent.click(screen.getByLabelText(/I have reviewed the live values/i));
    fireEvent.click(screen.getByRole('button', { name: /Execute Safe Field Restore/i }));
    expect(globalThis.fetch).not.toHaveBeenCalled();
    fireEvent.click(screen.getByLabelText(/I reviewed the selected fields/i));
    fireEvent.click(screen.getByRole('button', { name: /Execute Safe Field Restore/i }));

    await waitFor(() => {
      expect(screen.getByText(/Safe Restore Applied to Department/i)).toBeInTheDocument();
    });
    vi.unstubAllGlobals();
  });
});
