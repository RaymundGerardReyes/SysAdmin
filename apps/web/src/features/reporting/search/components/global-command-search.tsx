'use client';

import { useEffect, useId, useState, type FormEvent } from 'react';
import { Dialog } from '@/components/ui/dialog';
import Image from 'next/image';
import searchIcon from '@/assets/workspace/Search.svg';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import { executeAuthorizedRankedSearch, type RankedSearchHitDto } from '../api/search.client';
import { RankedSearchResults } from './ranked-search-results';

export function GlobalCommandSearch() {
  const [open, setOpen] = useState(false);
  const [query, setQuery] = useState('');
  const [hits, setHits] = useState<ReadonlyArray<RankedSearchHitDto>>([]);
  const [isSearching, setIsSearching] = useState(false);
  const inputId = useId();

  useEffect(() => {
    const onKeyDown = (e: KeyboardEvent) => {
      if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
        e.preventDefault();
        setOpen(true);
      }
    };
    window.addEventListener('keydown', onKeyDown);
    return () => window.removeEventListener('keydown', onKeyDown);
  }, []);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    if (!query.trim()) {
      setHits([]);
      return;
    }
    setIsSearching(true);
    try {
      const res = await executeAuthorizedRankedSearch(query.trim());
      setHits(res.hits);
    } finally {
      setIsSearching(false);
    }
  };

  return (
    <>
      <Button type="button" title="Search Workspace (Ctrl+K)" onClick={() => setOpen(true)}>
        <Image src={searchIcon} width={18} height={18} alt="" unoptimized />
        <span className="sr-only">Search Workspace (Ctrl+K)</span>
      </Button>
      <Dialog
        open={open}
        onClose={() => setOpen(false)}
        title="Authorized Workspace Search"
        description="RBAC-filtered PostgreSQL FTS + trigram ranked search across operational domains."
      >
        <search aria-label="Global workspace search">
          <form onSubmit={handleSubmit} style={{ display: 'flex', flexWrap: 'wrap', gap: '0.5rem', marginBlockEnd: '1rem' }}>
            <label htmlFor={inputId} className="visually-hidden">
              Search workspace records
            </label>
            <Input
              id={inputId}
              type="search"
              disableAutocorrect
              autoFocus
              value={query}
              onChange={(e) => setQuery(e.target.value)}
              style={{ flex: 1 }}
            />
            <Button type="submit" variant="primary" disabled={isSearching}>
              {isSearching ? 'Searching…' : 'Search'}
            </Button>
            <Button type="button" onClick={() => setOpen(false)}>
              Close
            </Button>
          </form>
        </search>
        <RankedSearchResults queryText={query} hits={hits} onSelectHit={() => setOpen(false)} />
      </Dialog>
    </>
  );
}
