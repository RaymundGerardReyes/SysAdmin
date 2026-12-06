import { KpiGridSkeleton, Skeleton, TableSkeleton } from '@/components/ui/skeleton';

export default function OverviewLoading() {
  return (
    <div className="flex flex-col gap-6" aria-busy="true">
      <div className="flex flex-wrap items-center justify-between gap-4">
        <div className="flex flex-col gap-2">
          <Skeleton className="h-8 w-72 rounded-lg" />
          <Skeleton className="h-4 w-96 max-w-full rounded" />
        </div>
        <Skeleton className="h-9 w-44 rounded-full" />
      </div>
      <KpiGridSkeleton count={6} />
      <TableSkeleton rows={5} columns={3} />
    </div>
  );
}
