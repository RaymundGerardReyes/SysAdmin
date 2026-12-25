import { AlertBanner } from '@/components/ui/alert-banner';

export interface OptimisticVersionGuardProps {
  readonly expectedRowVersion: number;
  readonly hasConflict?: boolean;
  readonly onReload?: () => void;
  readonly onReloadLatest?: () => void;
}

export function OptimisticVersionGuard({
  expectedRowVersion,
  hasConflict = false,
  onReload,
  onReloadLatest
}: OptimisticVersionGuardProps) {
  const reloadHandler = onReload ?? onReloadLatest;

  return (
    <>
      <input type="hidden" name="expectedRowVersion" value={expectedRowVersion} />
      {hasConflict ? (
        <AlertBanner tone="danger" role="alert" title="Concurrent Update Detected (HTTP 409)">
          <p style={{ margin: '0 0 0.5rem' }}>
            Another administrator saved changes to this record (expected version #{expectedRowVersion}). Reload the latest state before submitting again.
          </p>
          {reloadHandler ? (
            <button type="button" className="eq-btn" onClick={reloadHandler}>
              Reload Latest Record
            </button>
          ) : null}
        </AlertBanner>
      ) : null}
    </>
  );
}
