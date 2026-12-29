import Link from 'next/link';
import { PageHeading, WorkspaceDataError } from '@/components/ui/workspace-panel';
import { serverApiFetch } from '@/lib/api/server-fetch';
import { AlertBanner } from '@/components/ui/alert-banner';
import { Badge } from '@/components/ui/badge';
import { SafeFieldRestoreWizard } from '@/features/governance/restore/components/safe-field-restore-wizard';
import type { DiffFieldViewModel } from '@/features/governance/audit/components/version-diff-viewer';
import { formatIsoDate } from '@/lib/utils/dates';
import type { ApiSchema } from '@/types/openapi.generated';

function mapDiffStatus(code: number): DiffFieldViewModel['statusLabel'] {
  switch (code) {
    case 1:
      return 'Restorable';
    case 2:
      return 'ConflictModifiedSinceTarget';
    case 3:
      return 'MissingInTargetVersion';
    case 4:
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

  const qs = new URLSearchParams({ entityType, entityId, limit: '25' });
  const { data: versionsData, error: versionsError } = await serverApiFetch<
    ReadonlyArray<ApiSchema<'RecordVersionSummaryDto'>>
  >(`/api/v1/governance/safe-restore/versions?${qs.toString()}`);

  const versions = versionsData ?? [];
  const selectedVersionId = versionId ? versions.find((v) => v.id === versionId)?.id : undefined;

  const { data: diffData, error: diffError } = selectedVersionId
    ? await serverApiFetch<ApiSchema<'RecordVersionDiffDto'>>(
        `/api/v1/governance/safe-restore/versions/${encodeURIComponent(selectedVersionId)}/diff`
      )
    : { data: null, error: null };

  const diffs: ReadonlyArray<DiffFieldViewModel> = (diffData?.fieldDiffs ?? []).map((d) => ({
    fieldName: d.fieldName,
    targetValueJson: d.targetValueJson,
    currentLiveValueJson: d.currentLiveValueJson,
    statusLabel: mapDiffStatus(Number(d.status))
  }));

  return (
    <div>
      <p style={{ marginBlockStart: 0 }}>
        <Link href="/governance/audit">Back to Audit Trail</Link>
      </p>
      <PageHeading title={'Review ' + entityType + ' restore'} tag="Audit & versions / Field-level restore"
        description="Choose a historical version and review each field against the live record." />
      {versionId && !selectedVersionId && <AlertBanner tone="warning" title="Version unavailable">
        Choose a version from this record’s history.
      </AlertBanner>}

      <section className="eq-panel" aria-labelledby="version-history-heading" style={{ marginBlockEnd: '1.25rem' }}>
        <h2 id="version-history-heading" style={{ fontSize: '1rem', margin: '0 0 0.5rem' }}>
          Captured Record Versions ({versions.length})
        </h2>
        <WorkspaceDataError error={versionsError} />
        {versionsError ? null : versions.length === 0 ? (
          <AlertBanner tone="info" title="No historical snapshots captured yet">
            Record versions are captured automatically when audited mutations commit against {entityType} ({entityId}).
          </AlertBanner>
        ) : (
          <ul style={{ listStyle: 'none', padding: 0, margin: 0, display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
            {versions.map((v) => {
              const active = v.id === selectedVersionId;
              return (
                <li key={v.id}>
                  <Link
                    href={`/governance/audit/restore/${encodeURIComponent(entityType)}/${encodeURIComponent(entityId)}?versionId=${encodeURIComponent(v.id)}`}
                    className={active ? 'eq-btn eq-btn-primary' : 'eq-btn'}
                    aria-current={active ? 'true' : undefined}
                    style={{ textDecoration: 'none', display: 'inline-flex', gap: '0.35rem', alignItems: 'center' }}
                  >
                    <span>v{String(v.versionNumber)}</span>
                    <Badge variant={active ? 'accent' : 'neutral'}>{formatIsoDate(v.capturedAtUtc)}</Badge>
                  </Link>
                </li>
              );
            })}
          </ul>
        )}
      </section>

      <WorkspaceDataError error={diffError} />
      {selectedVersionId && diffData && (diffData.entityId !== entityId || diffData.entityType !== entityType ||
        diffData.targetVersionId !== selectedVersionId) ? (
        <AlertBanner tone="warning" title="This version does not match the selected record." />
      ) : selectedVersionId && diffData ? (
        <SafeFieldRestoreWizard key={selectedVersionId}
          entityType={entityType}
          entityId={entityId}
          targetVersionId={selectedVersionId}
          targetVersionNumber={Number(diffData.targetVersionNumber ?? 1)}
          currentLiveRowVersion={Number(diffData.currentLiveRowVersion ?? 1)}
          currentLiveSnapshotJson={diffData.currentLiveSnapshotJson ?? '{}'}
          diffs={diffs}
        />
      ) : null}
    </div>
  );
}
