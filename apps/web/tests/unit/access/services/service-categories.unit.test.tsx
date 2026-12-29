import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { CreateServiceDialog } from '@/features/access/services/components/create-service-dialog';
import { EditServiceModal } from '@/features/access/services/components/edit-service-modal';
import {
  SERVICE_CATEGORIES, buildServiceCategoryOptions, suggestServiceCategory
} from '@/features/access/services/service-categories';

const created = {
  id: 'svc', businessId: 'SVC-00011', name: 'Zoom', status: 'Active', rowVersion: 1,
  createdByActorId: 'a', createdByDisplayName: 'Admin', createdAtUtc: '2026-12-29T00:00:00Z'
};
const stubFetch = (body: unknown) => {
  const mock = vi.fn(async (_url: RequestInfo | URL, _init?: RequestInit) =>
    new Response(JSON.stringify(body), { status: 200, headers: { 'content-type': 'application/json' } }));
  vi.stubGlobal('fetch', mock);
  return mock;
};
const sentBody = (mock: ReturnType<typeof stubFetch>) => JSON.parse(String(mock.mock.calls[0][1]?.body));

describe('Service category presets', () => {
  afterEach(() => vi.unstubAllGlobals());

  it.each([
    ['ChatGPT', 'AI Assistant'], ['Claude', 'AI Assistant'], ['Claude Code', 'Developer Tools'],
    ['Grammarly Business', 'Writing & Grammar'], ['zoom', 'Video Meetings'], ['Canva Pro', 'Design & Creative'],
    ['Zoomer Payroll', null], ['', null]
  ])('suggests a category for %s', (name, expected) => {
    expect(suggestServiceCategory(name)).toBe(expected);
  });

  it('fits the database limit and keeps stored values that are not presets', () => {
    expect(new Set(SERVICE_CATEGORIES).size).toBe(SERVICE_CATEGORIES.length);
    expect(SERVICE_CATEGORIES.every((c) => c.length <= 80)).toBe(true);
    expect(buildServiceCategoryOptions('SaaS')[0]).toEqual({ value: 'SaaS', label: 'SaaS (current)' });
    expect(buildServiceCategoryOptions('Other')).toHaveLength(SERVICE_CATEGORIES.length);
  });

  it('fills in the suggestion, and never overrides a category the admin picked', async () => {
    const fetchMock = stubFetch(created);
    const onCreated = vi.fn();
    render(<CreateServiceDialog onClose={vi.fn()} onCreated={onCreated} />);
    const name = screen.getByLabelText(/Service Name/);
    const category = screen.getByRole('combobox', { name: /Category/ });
    expect(category).toHaveValue('');
    expect(category).toBeRequired();

    fireEvent.change(name, { target: { value: 'Zoom' } });
    expect(category).toHaveValue('Video Meetings');
    expect(category).toHaveAccessibleDescription(/Suggested from the name/);
    fireEvent.change(category, { target: { value: 'Other' } });
    fireEvent.change(name, { target: { value: 'Canva' } });
    expect(category).toHaveValue('Other');

    fireEvent.click(screen.getByRole('button', { name: 'Register Service' }));
    await waitFor(() => expect(onCreated).toHaveBeenCalledWith(expect.objectContaining({ category: 'Other' })));
    expect(sentBody(fetchMock)).toMatchObject({ name: 'Canva', category: 'Other' });
  });

  it('keeps an old free-text category when another field is edited', async () => {
    const fetchMock = stubFetch({ id: 'svc', name: 'Zoom', status: 'Active', rowVersion: 2 });
    render(
      <EditServiceModal open onClose={vi.fn()} onUpdated={vi.fn()}
        service={{ ...created, category: 'SaaSasd', providerVendor: null, portalUrl: null, notes: null }} />
    );
    expect(screen.getByRole('combobox', { name: /Category/ })).toHaveValue('SaaSasd');
    fireEvent.change(screen.getByLabelText(/Provider Vendor/), { target: { value: 'Zoom Inc' } });
    fireEvent.click(screen.getByRole('button', { name: 'Save Service' }));
    await waitFor(() => expect(fetchMock).toHaveBeenCalled());
    expect(sentBody(fetchMock)).toMatchObject({ category: 'SaaSasd', providerVendor: 'Zoom Inc' });
  });
});
