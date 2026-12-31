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
        Search &amp; export
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1rem' }}>
        Search every record you are allowed to see, download operational reports, or pull live Bigin CRM activity via our GET-only API gateway.{' '}
        <Link href="/reporting/crm-intelligence" style={{ fontWeight: 600, color: 'var(--brand-accent)' }}>
          Open Live Bigin CRM Reports →
        </Link>
      </p>

      <section
        aria-labelledby="zbigin-callout-heading"
        style={{
          marginBlockEnd: '1.25rem',
          padding: '1rem 1.25rem',
          border: '1px solid var(--border-subtle)',
          borderRadius: '0.75rem',
          background: 'var(--surface-card)',
          display: 'flex',
          flexWrap: 'wrap',
          alignItems: 'center',
          justifyContent: 'space-between',
          gap: '0.75rem'
        }}
      >
        <div>
          <h2 id="zbigin-callout-heading" style={{ margin: 0, fontSize: '1rem' }}>
            Zoho Bigin Live API Gateway (GET-Only .READ)
          </h2>
          <p style={{ margin: '0.25rem 0 0', fontSize: '0.8125rem', color: 'var(--text-muted)' }}>
            Connect Zoho Bigin directly to sync Tasks, Events, Calls, and Notes into live Upcoming Itineraries, 15-minute burst Talk KPIs, and automated Google Chat schedules — without Google Sheets or manual CSV exports.
          </p>
        </div>
        <Link
          href="/reporting/crm-intelligence"
          style={{
            fontWeight: 600,
            fontSize: '0.875rem',
            color: '#fff',
            background: '#7A159D',
            padding: '0.5rem 0.9rem',
            borderRadius: '0.5rem',
            textDecoration: 'none'
          }}
        >
          Open CRM Gateway &amp; Reports →
        </Link>
      </section>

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
