import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { RankedSearchResults } from '@/features/reporting/search/components/ranked-search-results';

describe('RankedSearchResults unit', () => {
  it('renders authorized hits with domain category and match tier badges', () => {
    render(
      <RankedSearchResults
        queryText="Elena"
        hits={[
          {
            domainCategory: 'Core',
            entityType: 'Employee',
            entityId: 'emp-1',
            businessId: 'EMP-204',
            title: 'Elena Cruz',
            subtitle: 'Director of Operations · Operations',
            routePath: '/core/employees/emp-1',
            matchTier: 1,
            rankScore: 0.98
          }
        ]}
      />
    );

    const link = screen.getByRole('link', { name: 'Elena Cruz' });
    expect(link).toHaveAttribute('href', '/core/employees/emp-1');
    expect(screen.getByText('Core')).toBeInTheDocument();
    expect(screen.getByText('Tier 1')).toBeInTheDocument();
  });

  it('renders empty state announcement when no authorized hits match', () => {
    render(<RankedSearchResults queryText="HiddenSectionTerm" hits={[]} />);
    expect(screen.getByRole('status')).toHaveTextContent(/No authorized records matched/i);
  });
});
