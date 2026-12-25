import { cn } from '@/lib/utils/cn';

export interface SkeletonProps {
  readonly className?: string;
}

export function Skeleton({ className }: SkeletonProps) {
  return <div aria-hidden="true" className={cn('eq-skeleton', className)} />;
}

export function KpiGridSkeleton({ count = 6 }: { readonly count?: number }) {
  return (
    <div
      role="status"
      aria-label="Loading metrics"
      className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-6"
    >
      {Array.from({ length: count }).map((_, idx) => (
        <div
          key={idx}
          className="rounded-xl border border-border-subtle bg-surface-card p-4 shadow-xs"
        >
          <Skeleton className="h-3.5 w-24 rounded" />
          <Skeleton className="mt-3 h-7 w-14 rounded-md" />
        </div>
      ))}
    </div>
  );
}

export function TableSkeleton({
  rows = 6,
  columns = 4
}: {
  readonly rows?: number;
  readonly columns?: number;
}) {
  return (
    <div
      role="status"
      aria-label="Loading table data"
      className="overflow-hidden rounded-xl border border-border-subtle bg-surface-card shadow-xs"
    >
      <div className="border-b border-border-subtle px-4 py-3.5">
        <Skeleton className="h-5 w-48 rounded" />
      </div>
      <div className="divide-y divide-border-subtle">
        {Array.from({ length: rows }).map((_, rowIdx) => (
          <div
            key={rowIdx}
            className="grid gap-4 px-4 py-3.5"
            style={{ gridTemplateColumns: `repeat(${columns}, minmax(0, 1fr))` }}
          >
            {Array.from({ length: columns }).map((__, colIdx) => (
              <Skeleton
                key={colIdx}
                className={cn('h-4 rounded', colIdx === 0 ? 'w-4/5' : 'w-3/5')}
              />
            ))}
          </div>
        ))}
      </div>
    </div>
  );
}
