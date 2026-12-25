import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { RankedSearchResults } from '@/features/reporting/search/components/ranked-search-results';
import { SheetExportCard } from '@/features/reporting/exports/components/sheet-export-card';
import { ReportFileExportCard } from '@/features/reporting/exports/components/report-file-export-card';
import { Button } from '@/components/ui/button';
import { Input } from '@/components/ui/input';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function ReportingPage({
  searchParams
}: {
  readonly searchParams: Promise<{ q?: string }>;
}) {
  const { q = '' } = await searchParams;
  const trimmed = q.trim();
  const { data } = trimmed
    ? await serverApiFetch<ApiSchema<'RankedSearchResultDto'>>(
        `/api/v1/reporting/search?q=${encodeURIComponent(trimmed)}`
      )
    : { data: null };

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Authorized Ranked Search &amp; Export
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1rem' }}>
        Authorization-first PostgreSQL FTS + trigram ranking with hidden heading suppression and outbox-isolated Google Sheets export.{' '}
        <Link href="/reporting/crm-intelligence" style={{ fontWeight: 600, color: 'var(--brand-accent)' }}>
          Open CRM Intelligence Studio →
        </Link>
      </p>

      <search aria-label="Workspace ranked search" style={{ marginBlockEnd: '1.25rem' }}>
        <form action="/reporting" method="GET" style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
          <label htmlFor="reporting-search-q" className="visually-hidden">
            Search Query
          </label>
          <Input
            id="reporting-search-q"
            name="q"
            type="search"
            disableAutocorrect
            defaultValue={trimmed}
            style={{ flex: '1 1 18rem' }}
          />
          <Button type="submit" variant="primary">
            Search Records
          </Button>
        </form>
      </search>

      <RankedSearchResults queryText={trimmed} hits={data?.hits ?? []} />

      <ReportFileExportCard />

      <SheetExportCard />
    </div>
  );
}
