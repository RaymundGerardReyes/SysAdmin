import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { GlobalCommandSearch } from '@/features/reporting/search/components/global-command-search';

describe('GlobalCommandSearch integration', () => {
  it('opens on Ctrl+K, queries ranked search API, and displays authorized hits', async () => {
    vi.stubGlobal(
      'fetch',
      vi.fn().mockResolvedValue({
        ok: true,
        status: 200,
        json: async () => ({
          queryText: 'Figma',
          returnedCount: 1,
          hits: [
            {
              domainCategory: 'Billing',
              entityType: 'Subscription',
              entityId: 'sub-1',
              businessId: 'SUB-FIGMA01',
              title: 'Figma Organization',
              subtitle: 'Monthly · PHP 2,500.00',
              routePath: '/billing/subscriptions/sub-1',
              matchTier: 1,
              rankScore: 0.99
            }
          ]
        })
      })
    );

    render(<GlobalCommandSearch />);
    fireEvent.keyDown(window, { key: 'k', ctrlKey: true });

    const searchInput = screen.getByLabelText(/Search workspace records/i);
    fireEvent.change(searchInput, { target: { value: 'Figma' } });
    fireEvent.submit(searchInput.closest('form')!);

    await waitFor(() => {
      expect(screen.getByRole('link', { name: 'Figma Organization' })).toBeInTheDocument();
    });
    vi.unstubAllGlobals();
  });
});
