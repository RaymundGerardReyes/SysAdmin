import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { CreateServiceAccountModal } from '@/features/access/accounts/components/create-service-account-modal';
import { EditServiceAccountModal } from '@/features/access/accounts/components/edit-service-account-modal';
import type { ServiceAccountDto } from '@/features/access/accounts/api/service-accounts.client';

const ACC = '01a2490e-5df9-707f-a29d-84aaa56a7999';
const SVC = '01a2490e-5df9-707f-a29d-84aaa56a7963';
const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
const lastBody = (mock: ReturnType<typeof vi.fn>) =>
  JSON.parse(String((mock.mock.calls.at(-1)![1] as RequestInit).body));

beforeEach(() => {
  HTMLDialogElement.prototype.showModal = vi.fn(function (this: HTMLDialogElement) { this.setAttribute('open', ''); });
  HTMLDialogElement.prototype.close = vi.fn(function (this: HTMLDialogElement) { this.removeAttribute('open'); });
});
afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe('Adding a login', () => {
  const setup = () => {
    const fetchMock = vi.fn(async (_url: RequestInfo | URL, init?: RequestInit) => json({
      id: ACC, serviceId: SVC, accountIdentifier: 'team@canva.test', displayLabel: 'Design team', isSharedAccount: true,
      externalStatus: 'PendingVerification', verificationStatus: 'Unverified', rowVersion: 1,
      hasStoredPassword: Boolean(JSON.parse(String(init?.body)).password)
    }, 201));
    vi.stubGlobal('fetch', fetchMock);
    const onCreated = vi.fn();
    render(<CreateServiceAccountModal open service={{ id: ` ${SVC} `, name: 'Canva', businessId: 'SVC-00001' }}
      onClose={vi.fn()} onCreated={onCreated} />);
    fireEvent.change(screen.getByLabelText(/Email address or username/i), { target: { value: 'team@canva.test' } });
    fireEvent.change(screen.getByLabelText(/Name for this login/i), { target: { value: 'Design team' } });
    return { fetchMock, onCreated };
  };
  const save = () => fireEvent.click(screen.getByRole('button', { name: 'Save login' }));

  it('asks for the password beside that field, keeps it hidden, and sends it exactly as typed', async () => {
    const { fetchMock, onCreated } = setup();
    save();
    expect(await screen.findByText(/Enter the password, or choose company sign-in/i)).toBeInTheDocument();
    const password = screen.getByLabelText(/^Password/);
    expect(password).toHaveAttribute('aria-invalid', 'true');
    expect(fetchMock).not.toHaveBeenCalled();

    expect(password).toHaveAttribute('type', 'password');
    fireEvent.click(screen.getByRole('button', { name: 'Show password' }));
    expect(password).toHaveAttribute('type', 'text');
    fireEvent.change(password, { target: { value: ' spaces kept ' } });
    save();
    await waitFor(() => expect(onCreated).toHaveBeenCalledWith(expect.objectContaining({ hasStoredPassword: true })));
    expect(lastBody(fetchMock)).toMatchObject({ serviceId: SVC, accountIdentifier: 'team@canva.test', password: ' spaces kept ' });
    expect(password).toHaveValue('');
  });

  it('never sends a typed password after company sign-in is chosen', async () => {
    const { fetchMock, onCreated } = setup();
    fireEvent.change(screen.getByLabelText(/^Password/), { target: { value: 'typed-by-mistake' } });
    fireEvent.click(screen.getByRole('radio', { name: /company sign-in/i }));
    expect(screen.queryByLabelText(/^Password/)).toBeNull();
    save();
    await waitFor(() => expect(onCreated).toHaveBeenCalled());
    expect(lastBody(fetchMock).password).toBeNull();
  });
});

describe('Editing a login', () => {
  const account = {
    id: ACC, serviceId: SVC, serviceBusinessId: 'SVC-00001', serviceName: 'Canva', accountIdentifier: 'team@canva.test',
    displayLabel: 'Design team', isSharedAccount: true, externalStatus: 'Active', verificationStatus: 'Verified',
    verifiedAtUtc: null, activeAssignmentCount: 0, rowVersion: 3, hasStoredPassword: true, passwordUpdatedAtUtc: null
  } satisfies ServiceAccountDto;

  const setup = async () => {
    const fetchMock = vi.fn(async (_url: RequestInfo | URL, init?: RequestInit) => init?.method === 'PUT'
      ? json({ id: ACC, displayLabel: 'Design team', hasStoredPassword: true, rowVersion: 4 })
      : json(account));
    vi.stubGlobal('fetch', fetchMock);
    const onUpdated = vi.fn();
    render(<EditServiceAccountModal account={account} onClose={vi.fn()} onUpdated={onUpdated} />);
    await screen.findByLabelText(/^New password/);
    return { fetchMock, onUpdated };
  };
  const save = () => fireEvent.click(screen.getByRole('button', { name: 'Save changes' }));

  it('keeps the saved password when the field is left blank', async () => {
    const { fetchMock, onUpdated } = await setup();
    save();
    await waitFor(() => expect(onUpdated).toHaveBeenCalledWith(expect.anything(), false));
    expect(lastBody(fetchMock)).toMatchObject({ newPassword: null, removePassword: false, expectedRowVersion: 3 });
  });

  it('removes the password only when asked, ignoring anything typed', async () => {
    const { fetchMock, onUpdated } = await setup();
    fireEvent.change(screen.getByLabelText(/^New password/), { target: { value: 'half-typed' } });
    fireEvent.click(screen.getByRole('checkbox', { name: /Remove the saved password/i }));
    save();
    await waitFor(() => expect(onUpdated).toHaveBeenCalledWith(expect.anything(), true));
    expect(lastBody(fetchMock)).toMatchObject({ newPassword: null, removePassword: true });
  });
});
