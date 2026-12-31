import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi, beforeEach } from 'vitest';
import { CreateSubscriptionModal } from '@/features/billing/subscriptions/components/create-subscription-modal';
import { FloatingGoogleChatWidget } from '@/components/navigation/floating-google-chat-widget';

vi.mock('next/navigation', () => ({
  usePathname: () => '/billing/subscriptions'
}));

describe('Register Vendor Subscription (SUB-00001 + UUIDv7) & Floating Google Chat Toggle', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
  });

  it('auto-assigns SUB-00001 on server, picks service via EntityCombobox UUIDv7, and returns creator attribution', async () => {
    const svcUuid = '0193a8f2-7c41-7b2d-9e54-8a1c6f02d731';
    const subUuid = '0193a8f2-7c41-7b2d-9e54-8a1c6f02d799';
    const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
      const url = String(input);
      if (url.includes('/api/v1/access/services')) {
        return new Response(
          JSON.stringify({
            items: [
              {
                id: svcUuid,
                businessId: 'SVC-00001',
                name: 'ChatGPT',
                category: 'AI',
                providerVendor: 'OpenAI',
                portalUrl: null,
                status: 'Active',
                notes: null,
                rowVersion: 1,
                createdByActorId: 'admin@eduquest.internal',
                createdByDisplayName: 'Raymund Admin',
                createdAtUtc: '2026-12-06T01:00:00Z'
              }
            ],
            nextCursor: null,
            hasMore: false
          }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }

      const body = JSON.parse(String(init?.body ?? '{}'));
      expect(body.businessId).toBeNull();
      expect(body.serviceId).toBe(svcUuid);
      expect(body.cycle).toBe(1);

      return new Response(
        JSON.stringify({
          id: subUuid,
          businessId: 'SUB-00001',
          serviceId: svcUuid,
          planName: 'Team Pro',
          cycle: 'Monthly',
          expectedAmount: 2500,
          currencyCode: 'PHP',
          verificationStatus: 'Unverified',
          rowVersion: 1,
          createdByActorId: 'admin@eduquest.internal',
          createdByDisplayName: 'Raymund Admin',
          createdAtUtc: '2026-12-06T01:15:00Z'
        }),
        { status: 201, headers: { 'Content-Type': 'application/json' } }
      );
    });
    vi.stubGlobal('fetch', fetchMock);

    const onCreated = vi.fn();
    render(<CreateSubscriptionModal open={true} onClose={vi.fn()} onCreated={onCreated} />);

    expect(screen.getByText(/Auto-assigned sequentially/i)).toBeInTheDocument();
    expect(screen.queryByLabelText(/Subscription ID/i)).not.toBeInTheDocument();

    const combobox = await screen.findByLabelText(/Catalog Service/i);
    fireEvent.focus(combobox);
    const option = await screen.findByText(/ChatGPT/i);
    fireEvent.click(option);

    fireEvent.change(screen.getByLabelText(/Expected Amount/i), { target: { value: '2500' } });
    fireEvent.change(screen.getByLabelText(/Plan Name/i), { target: { value: 'Team Pro' } });
    fireEvent.click(screen.getByRole('button', { name: 'Register Subscription' }));

    await waitFor(() => expect(onCreated).toHaveBeenCalledTimes(1));
    expect(onCreated).toHaveBeenCalledWith(
      expect.objectContaining({
        businessId: 'SUB-00001',
        serviceId: svcUuid,
        serviceName: 'ChatGPT',
        createdByDisplayName: 'Raymund Admin',
        createdAtUtc: '2026-12-06T01:15:00Z'
      })
    );
  });

  it('renders floating Google Chat toggle with popoverTarget and copies panel link', async () => {
    const writeText = vi.fn().mockResolvedValue(undefined);
    Object.defineProperty(navigator, 'clipboard', { value: { writeText }, configurable: true });

    render(<FloatingGoogleChatWidget userDisplayName="Raymund Admin" chatUrl="https://chat.google.com/room/ops" />);

    const fab = screen.getByRole('button', { name: /Open Google Chat quick panel/i });
    expect(fab).toHaveAttribute('popovertarget');

    // Both actions live in a collapsed menu. jsdom does not open one on click.
    screen.getByLabelText('More chat actions').closest('details')!.open = true;
    const link = screen.getByRole('link', { name: /Open Google Chat/i });
    expect(link).toHaveAttribute('href', 'https://chat.google.com/room/ops');
    expect(link).toHaveAttribute('rel', 'noopener noreferrer');

    fireEvent.click(screen.getByRole('button', { name: /Copy Current Panel Link/i }));
    await waitFor(() => expect(writeText).toHaveBeenCalledTimes(1));
    expect(await screen.findByText(/Panel link copied for Google Chat/i)).toBeInTheDocument();
  });
});
