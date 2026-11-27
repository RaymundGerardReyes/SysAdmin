import { Button } from '@/components/ui/button';

export interface CursorPaginationProps {
  readonly hasMore: boolean;
  readonly nextCursor: string | null;
  readonly isLoading?: boolean;
  readonly onLoadMore?: (cursor: string) => void;
  readonly onNext?: (cursor: string) => void;
}

export function CursorPagination({
  hasMore,
  nextCursor,
  isLoading = false,
  onLoadMore,
  onNext
}: CursorPaginationProps) {
  if (!hasMore || !nextCursor) return null;
  const handler = onLoadMore ?? onNext;

  return (
    <div style={{ marginBlockStart: '1rem', display: 'flex', justifyContent: 'center' }}>
      <Button disabled={isLoading} onClick={() => handler?.(nextCursor)}>
        {isLoading ? 'Loading More Records…' : 'Load Next Page'}
      </Button>
    </div>
  );
}
