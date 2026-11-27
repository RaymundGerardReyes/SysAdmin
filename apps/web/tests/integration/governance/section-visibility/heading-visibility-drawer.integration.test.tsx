import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { HiddenSectionsDrawer } from '@/features/governance/section-visibility/components/hidden-sections-drawer';

describe('HiddenSectionsDrawer integration', () => {
  it('cascades hiding to child headings and blocks restoring child while parent is hidden', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: async () => ({
          documentKey: 'ops-handbook',
          normalizedRootHiddenPaths: ['sec-1'],
          cascadedDescendantPaths: ['sec-1.1']
        })
      })
    );

    render(
      <HiddenSectionsDrawer
        documentKey="ops-handbook"
        outline={[
          { sectionPath: 'sec-1', headingTitle: '1. Root Policy', level: 2, summary: 'Root text' },
          { sectionPath: 'sec-1.1', headingTitle: '1.1 Child Policy', level: 3, summary: 'Child text' }
        ]}
        initialHidden={[]}
      />
    );

    fireEvent.click(screen.getByLabelText(/Select sec-1$/i));
    fireEvent.click(screen.getByRole('button', { name: /Hide Selected \(1 Root\)/i }));

    expect(screen.getByText(/Cascaded child sections \(1\)/i)).toBeInTheDocument();
    fireEvent.change(screen.getAllByLabelText(/Audit Reason/i)[0]!, {
      target: { value: 'Scheduled policy review redaction.' }
    });
    fireEvent.click(screen.getByRole('button', { name: /Hide Selected Sections/i }));

    await waitFor(() => {
      expect(screen.getByText('Blocked by sec-1')).toBeInTheDocument();
    });

    fireEvent.click(screen.getByRole('button', { name: /Restore section sec-1\.1/i }));
    expect(screen.getByText(/Parent Section Still Hidden/i)).toBeInTheDocument();
    vi.unstubAllGlobals();
  });
});
