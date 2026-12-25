'use client';

import { useId, type FormEvent, type ReactNode } from 'react';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';

export interface FilterToolbarProps {
  readonly searchLabel: string;
  readonly query: string;
  readonly onQueryChange: (next: string) => void;
  readonly onSubmit?: () => void;
  readonly onSubmitSearch?: () => void;
  readonly onReset?: () => void;
  readonly extraControls?: ReactNode;
}

/**
 * Wrapped in semantic <search> landmark with explicit <label> per modern-web-guidance (forms).
 */
export function FilterToolbar({
  searchLabel,
  query,
  onQueryChange,
  onSubmit,
  onSubmitSearch,
  onReset,
  extraControls
}: FilterToolbarProps) {
  const inputId = useId();

  const handleSubmit = (e: FormEvent) => {
    e.preventDefault();
    (onSubmitSearch ?? onSubmit)?.();
  };

  return (
    <search aria-label={searchLabel} style={{ marginBlockEnd: '1rem' }}>
      <form
        onSubmit={handleSubmit}
        style={{
          display: 'flex',
          flexWrap: 'wrap',
          alignItems: 'flex-end',
          gap: '0.75rem'
        }}
      >
        <div className="eq-field" style={{ marginBlockEnd: 0, flex: '1 1 16rem' }}>
          <label htmlFor={inputId} style={{ fontWeight: 600 }}>
            {searchLabel}
          </label>
          <Input
            id={inputId}
            type="search"
            value={query}
            disableAutocorrect
            onChange={(e) => onQueryChange(e.target.value)}
          />
        </div>
        {extraControls}
        <Button type="submit" variant="primary">
          Filter
        </Button>
        {onReset ? (
          <Button type="button" onClick={onReset}>
            Reset
          </Button>
        ) : null}
      </form>
    </search>
  );
}
