import { resolveServerSession } from '@/lib/auth/session.server';
import { hasPermission } from '@/lib/auth/permission-guard';
import Link from 'next/link';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { AlertBanner } from '@/components/ui/alert-banner';
import { DuplicatePersonReviewBanner } from '@/features/core/employees/components/duplicate-person-review-banner';
import { Employee360Header } from '@/features/core/employees/components/employee-360-header';
import { Employee360LifecycleActions } from '@/features/core/employees/components/employee-360-lifecycle-actions';
import { Employee360EntitlementsTab } from '@/features/core/employees/components/employee-360-entitlements-tab';
import type { ApiSchema } from '@/types/openapi.generated';

export default async function Employee360Page({
  params
}: {
  readonly params: Promise<{ employeeId: string }>;
}) {
  const { employeeId } = await params;
  const canInspect = hasPermission(await resolveServerSession(), 'Governance.SearchAuditEvents');
  const { data, error } = await serverApiFetch<ApiSchema<'Employee360ProfileDto'>>(
    `/api/v1/core/employees/${encodeURIComponent(employeeId)}/360`
  );

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href="/core/employees">Back to Employees</Link>
        {data && canInspect && <Link className="ml-5"
          href={'/governance/audit?entityType=Employee&entityId=' + encodeURIComponent(data.id)}>View history →</Link>}
      </p>
      {error || !data ? (
        <>
          <h1 id="main-heading" tabIndex={-1}>
            Employee unavailable
          </h1>
          <AlertBanner tone="warning" title={error?.summary ?? 'Employee profile unavailable'}>
            {error?.actionableGuidance ?? 'Return to the directory and choose an available employee.'}
          </AlertBanner>
        </>
      ) : (
        <>
          <DuplicatePersonReviewBanner
            employeeId={data.id}
            duplicateReviewStatus={data.duplicateReviewStatus}
            potentialDuplicateOfEmployeeId={data.potentialDuplicateOfEmployeeId}
            expectedRowVersion={Number(data.rowVersion ?? 1)}
          />
          <Employee360Header profile={data} />
          <Employee360LifecycleActions profile={data} key={data.id}
            employeeId={data.id}
            currentStatus={data.status}
            currentDepartmentId={data.departmentId}
            initialRowVersion={Number(data.rowVersion ?? 1)}
          />
          <Employee360EntitlementsTab entitlements={data.entitlements} />
        </>
      )}
    </div>
  );
}
