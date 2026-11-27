import { serverApiFetch } from '@/lib/api/server-fetch';
import {
  HiddenSectionsDrawer,
  type DocumentOutlineItem
} from '@/features/governance/section-visibility/components/hidden-sections-drawer';
import type { ApiSchema } from '@/types/openapi.generated';

const DEFAULT_DOCUMENT_KEY = 'ops-handbook';

const DEFAULT_OUTLINE: ReadonlyArray<DocumentOutlineItem> = [
  {
    sectionPath: 'sec-1',
    headingTitle: '1. Identity & Zero-Trust Access Policy',
    level: 2,
    summary: 'Cloudflare Access edge verification, Google OIDC subject binding, and session revocation.'
  },
  {
    sectionPath: 'sec-1.1',
    headingTitle: '1.1 Emergency User Lockout Procedure',
    level: 3,
    summary: 'Immediate session termination and Google Workspace registry synchronization.'
  },
  {
    sectionPath: 'sec-2',
    headingTitle: '2. Vendor Account & Subscription Governance',
    level: 2,
    summary: 'Shared account protection rules and verified next-due-date billing controls.'
  }
];

export default async function SectionVisibilityPage() {
  const { data } = await serverApiFetch<ReadonlyArray<ApiSchema<'HiddenSectionDto'>>>(
    `/api/v1/governance/section-visibility/hidden?documentKey=${DEFAULT_DOCUMENT_KEY}`
  );

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Heading-Based Section Visibility
      </h1>
      <p style={{ color: 'var(--text-muted)', marginBlockEnd: '1.25rem' }}>
        Select root or nested headings to hide with automatic descendant cascade and parent-first restore checks.
      </p>
      <HiddenSectionsDrawer
        documentKey={DEFAULT_DOCUMENT_KEY}
        outline={DEFAULT_OUTLINE}
        initialHidden={data ?? []}
      />
    </div>
  );
}
