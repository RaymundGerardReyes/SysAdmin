import { serverApiFetch } from '@/lib/api/server-fetch';
import { SafeFieldRestoreWizard } from '@/features/governance/restore/components/safe-field-restore-wizard';
import type { DiffFieldViewModel } from '@/features/governance/audit/components/version-diff-viewer';
import type { ApiSchema } from '@/types/openapi.generated';

function mapDiffStatus(code: number): DiffFieldViewModel['statusLabel'] {
  switch (code) {
    case 1:
      return 'Restorable';
    case 2:
      return 'ConflictModifiedSinceTarget';
    case 3:
      return 'ProtectedImmutable';
    default:
      return 'Unchanged';
  }
}

export default async function SafeRestoreEntityPage({
  params,
  searchParams
}: {
  readonly params: Promise<{ entityType: string; entityId: string }>;
  readonly searchParams: Promise<{ versionId?: string }>;
}) {
  const { entityType, entityId } = await params;
  const { versionId } = await searchParams;
  const targetVersionId = versionId ?? '00000000-0000-0000-0000-000000000001';

  const { data } = await serverApiFetch<ApiSchema<'RecordVersionDiffDto'>>(
    `/api/v1/governance/safe-restore/versions/${encodeURIComponent(targetVersionId)}/diff`
  );

  const diffs: ReadonlyArray<DiffFieldViewModel> = (data?.fieldDiffs ?? []).map((d) => ({
    fieldName: d.fieldName,
    targetValueJson: d.targetValueJson,
    currentLiveValueJson: d.currentLiveValueJson,
    statusLabel: mapDiffStatus(Number(d.status))
  }));

  return (
    <div>
      <h1 id="main-heading" tabIndex={-1} style={{ marginBlockStart: 0 }}>
        Safe Field Restore: {entityType}
      </h1>
      <SafeFieldRestoreWizard
        entityType={entityType}
        entityId={entityId}
        targetVersionId={targetVersionId}
        targetVersionNumber={Number(data?.targetVersionNumber ?? 1)}
        currentLiveRowVersion={Number(data?.currentLiveRowVersion ?? 1)}
        currentLiveSnapshotJson={data?.currentLiveSnapshotJson ?? '{}'}
        diffs={diffs}
      />
    </div>
  );
}
