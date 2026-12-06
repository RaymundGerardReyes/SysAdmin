import { describe, expect, it, vi, beforeEach } from 'vitest';
import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { CreateServiceAccountModal } from '@/features/access/accounts/components/create-service-account-modal';

describe('CreateServiceAccountModal per-field validation & UUID trimming', () => {
  beforeEach(() => {
    vi.restoreAllMocks();
    HTMLDialogElement.prototype.showModal = vi.fn(function (this: HTMLDialogElement) {
      this.setAttribute('open', '');
    });
    HTMLDialogElement.prototype.close = vi.fn(function (this: HTMLDialogElement) {
      this.removeAttribute('open');
    });
  });

  it('attaches vault reference error to Credential Vault Reference (not Service UUID) and accepts trimmed UUIDv7', async () => {
    const fetchMock = vi.fn(async () =>
      new Response(
        JSON.stringify({
          id: '01a2490e-5df9-707f-a29d-84aaa56a7999',
          serviceId: '01a2490e-5df9-707f-a29d-84aaa56a7963',
          accountIdentifier: 'ops@vendor.test',
          displayLabel: 'Vendor Ops',
          isSharedAccount: true,
          externalStatus: 'Active',
          verificationStatus: 'Unverified',
          rowVersion: 1
        }),
        { status: 201, headers: { 'Content-Type': 'application/json' } }
      )
    );
    vi.stubGlobal('fetch', fetchMock);

    const onCreated = vi.fn();
    render(
      <CreateServiceAccountModal
        open={true}
        defaultServiceId=" 01a2490e-5df9-707f-a29d-84aaa56a7963 "
        onClose={vi.fn()}
        onCreated={onCreated}
      />
    );

    fireEvent.change(screen.getByLabelText(/Account Identifier/i), { target: { value: 'ops@vendor.test' } });
    fireEvent.change(screen.getByLabelText(/Display Label/i), { target: { value: 'Vendor Ops' } });
    fireEvent.change(screen.getByLabelText(/Credential Vault Reference/i), { target: { value: 'not-a-vault-uri' } });
    fireEvent.click(screen.getByRole('button', { name: 'Register Service Account' }));

    expect(
      await screen.findByText(/Use vault:\/\/, dotenvx:\/\/, or env:\/\/ uppercase reference/i)
    ).toBeInTheDocument();
    expect(screen.getByLabelText(/Service UUID/i)).not.toHaveAttribute('aria-invalid', 'true');
    expect(screen.getByLabelText(/Credential Vault Reference/i)).toHaveAttribute('aria-invalid', 'true');
    expect(fetchMock).not.toHaveBeenCalled();

    fireEvent.change(screen.getByLabelText(/Credential Vault Reference/i), { target: { value: '' } });
    fireEvent.click(screen.getByRole('button', { name: 'Register Service Account' }));

    await waitFor(() => expect(onCreated).toHaveBeenCalledTimes(1));
  });
});
