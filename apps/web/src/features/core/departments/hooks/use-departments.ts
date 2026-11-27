'use client';

import { useCallback, useState } from 'react';
import { listDepartments, type DepartmentDto } from '../api/departments.client';

export function useDepartments(initialItems: ReadonlyArray<DepartmentDto> = []) {
  const [departments, setDepartments] = useState<ReadonlyArray<DepartmentDto>>(initialItems);
  const [nextCursor, setNextCursor] = useState<string | null>(null);
  const [hasMore, setHasMore] = useState(false);

  const reload = useCallback(async (cursor?: string) => {
    const page = await listDepartments(cursor);
    setDepartments(page.items);
    setNextCursor(page.nextCursor);
    setHasMore(page.hasMore);
  }, []);

  return { departments, setDepartments, nextCursor, hasMore, reload };
}
