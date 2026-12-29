import { existsSync } from 'node:fs';
import { join } from 'node:path';
import { describe, expect, it } from 'vitest';
import { findActiveNavItem, NAV_GROUPS } from '@/components/navigation/navigation-items';

describe('Workspace menu', () => {
  const items = NAV_GROUPS.flatMap((group) => group.items);

  it('links every item to its own existing page', () => {
    expect(new Set(items.map((i) => i.href)).size).toBe(items.length);
    for (const { href } of items) {
      expect(existsSync(join(process.cwd(), 'src/app/(workspace)', href, 'page.tsx')), href).toBe(true);
    }
  });

  it('highlights only the most specific item', () => {
    expect(findActiveNavItem('/reporting')?.label).toBe('Search & export');
    expect(findActiveNavItem('/reporting/crm-intelligence')?.label).toBe('CRM reports');
    expect(findActiveNavItem('/access/services/abc/accounts')?.label).toBe('Services & logins');
    expect(findActiveNavItem('/reporting-old')).toBeUndefined();
  });
});
