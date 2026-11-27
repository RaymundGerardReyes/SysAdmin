import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { AccessAssignmentMatrix } from '@/features/access/assignments/components/access-assignment-matrix';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function ServiceDetailPage({
  params
}: {
  readonly params: Promise<{ serviceId: string }>;
}) {
  const { serviceId } = await params;
  const { data: assignments } = await serverApiFetch<
    ReadonlyArray<ApiSchema<'ServiceEmployeeAccessItemDto'>>
  >(`/api/v1/access/assignments/by-service/${encodeURIComponent(serviceId)}`);

  return (
    <div>
      <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', marginBlockEnd: '1rem' }}>
        <Link href="/access/services">Back to Services Catalog</Link>
        <Link
          href={`/access/services/${encodeURIComponent(serviceId)}/accounts`}
          className="eq-btn"
          style={{ textDecoration: 'none' }}
        >
          View Vendor Service Accounts
        </Link>
      </div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Service Seat Assignments ({serviceId})
      </h1>
      <AccessAssignmentMatrix initialAssignments={assignments ?? []} />
    </div>
  );
}
