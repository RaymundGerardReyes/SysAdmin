import { fireEvent, render, screen, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { GrantAccessModal } from '@/features/access/assignments/components/grant-access-modal';
import { ServiceAccountTable } from '@/features/access/accounts/components/service-account-table';
import { SVC, account, employeesPage, json, pickAccount, problem } from './grant-access.fixtures';

function setup(accountsReply: () => Response) {
  vi.stubGlobal('fetch', vi.fn(async (input: RequestInfo | URL) =>
    String(input).includes('/service-accounts') ? accountsReply() : json(employeesPage)));
  render(
    <GrantAccessModal open scopedServiceId={SVC} scopedServiceLabel="Canva (SVC-001)" onGranted={vi.fn()} onClose={vi.fn()} />
  );
}

const openAccounts = async () => {
  const input = await screen.findByRole('combobox', { name: /^Login/i });
  fireEvent.focus(input);
  return input;
};
const chatCheckbox = () => screen.getByRole('checkbox', { name: /Google Chat/i });

describe('Service account search states', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('says none exist for this service and links to where one is registered', async () => {
    setup(() => json([]));
    expect(await screen.findByText('No logins are saved for Canva (SVC-001)')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Add a login' }))
      .toHaveAttribute('href', `/access/services/${SVC}/accounts`);
    await openAccounts();
    expect(screen.getByRole('option', { name: 'No logins are saved yet.' })).toBeInTheDocument();
    expect(screen.queryByText(/match your search/i)).not.toBeInTheDocument();
  });

  it('reports a failed request instead of an empty list, then recovers on retry', async () => {
    let calls = 0;
    setup(() => (++calls === 1 ? problem(503, 'API_UNREACHABLE', 'The API is unavailable.') : json([account()])));
    expect(await screen.findByText(/The API is unavailable/)).toBeInTheDocument();
    await openAccounts();
    expect(screen.getByRole('option', { name: /could not be loaded/i })).toBeInTheDocument();
    expect(screen.queryByText(/are registered for/i)).not.toBeInTheDocument();
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }));
    expect(await screen.findByRole('option', { name: /Canva Shared/ })).toBeInTheDocument();
  });

  it('says nothing matches only when accounts exist', async () => {
    setup(() => json([account()]));
    const input = await openAccounts();
    await screen.findByRole('option', { name: /Canva Shared/ });
    fireEvent.change(input, { target: { value: 'zzz' } });
    expect(screen.getByRole('option', { name: 'No logins match your search.' })).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Add a login' })).not.toBeInTheDocument();
  });

  it('explains that an unverified account must be verified before use', async () => {
    setup(() => json([account({ externalStatus: 'PendingVerification' })]));
    expect(await screen.findByText('No confirmed login for Canva (SVC-001)')).toBeInTheDocument();
    await openAccounts();
    expect(screen.getByRole('option', { name: /Choose Confirm login first/ })).toHaveAttribute('aria-disabled', 'true');
  });
});

describe('Google Chat notification eligibility', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('is off until an account is chosen, then available for one with a stored password', async () => {
    setup(() => json([account()]));
    expect(chatCheckbox()).toBeDisabled();
    expect(chatCheckbox()).toHaveAccessibleDescription(/Choose a login above first/i);
    await pickAccount();
    expect(chatCheckbox()).toBeEnabled();
  });

  it('stays off for an account without a stored password and says how to add one', async () => {
    setup(() => json([account({ hasStoredPassword: false })]));
    await pickAccount();
    expect(chatCheckbox()).toBeDisabled();
    expect(chatCheckbox()).toHaveAccessibleDescription(/no saved password.*Edit login/i);
    expect(screen.getByRole('link', { name: 'its logins' })).toHaveAttribute('href', `/access/services/${SVC}/accounts`);
  });

  it('shows that a new login has a saved password without ever showing the password', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => json(account({ externalStatus: 'PendingVerification' }), 201)));
    render(<ServiceAccountTable initialAccounts={[]} service={{ id: SVC, name: 'Canva', businessId: 'SVC-001' }} />);
    fireEvent.click(screen.getByRole('button', { name: 'Add login' }));
    fireEvent.change(screen.getByLabelText(/Email address or username/i), { target: { value: 'design@canva.internal' } });
    fireEvent.change(screen.getByLabelText(/Name for this login/i), { target: { value: 'Canva Shared' } });
    fireEvent.change(screen.getByLabelText(/^Password/), { target: { value: 'Canva-Pass-1' } });
    fireEvent.click(screen.getAllByRole('button', { name: 'Save login' }).at(-1)!);
    const row = (await screen.findByText('design@canva.internal')).closest('tr')!;
    expect(within(row).getByText('Saved')).toBeInTheDocument();
    expect(document.body.innerHTML).not.toContain('Canva-Pass-1');
  });
});
