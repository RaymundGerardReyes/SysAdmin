import { fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { GrantAccessModal } from '@/features/access/assignments/components/grant-access-modal';
import {
  ACCOUNT, EMPLOYEES, SVC, account, addEmployee, employeesPage, granted, json, pickAccount, problem
} from './grant-access.fixtures';

type GrantReply = (employeeId: string, attempt: number) => Response | Promise<Response>;

function setup(reply: GrantReply, options: { release?: (url: string) => Response; shared?: boolean; assigned?: string[]; statuses?: string[] } = {}) {
  const grants: { employeeId: string; key: string | null }[] = [];
  const attempts = new Map<string, number>();
  vi.stubGlobal('fetch', vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = String(input);
    if (url.includes('/service-accounts')) return json([account({ isSharedAccount: options.shared ?? true })]);
    if (url.includes('/core/employees')) {
      return json({ ...employeesPage, items: employeesPage.items.map((e, i) => ({ ...e, status: options.statuses?.[i] ?? e.status })) });
    }
    if (url.endsWith('/assignments/grant')) {
      const { employeeId } = JSON.parse(String(init?.body));
      grants.push({ employeeId, key: new Headers(init?.headers).get('Idempotency-Key') });
      const attempt = (attempts.get(employeeId) ?? 0) + 1;
      attempts.set(employeeId, attempt);
      return reply(employeeId, attempt);
    }
    if (url.includes('/credential-releases') && options.release) return options.release(url);
    return json({}, 404);
  }));
  const onGranted = vi.fn();
  const onClose = vi.fn();
  render(
    <GrantAccessModal open scopedServiceId={SVC} onGranted={onGranted} onClose={onClose}
      existingAssignments={(options.assigned ?? []).map((employeeId) => ({
        assignmentId: 'old', serviceId: SVC, serviceAccountId: ACCOUNT, accountIdentifier: 'x', isSharedAccount: true,
        employeeId, employeeBusinessId: 'E', employeeFullName: 'E', accessRole: 'Member', status: 'Active',
        grantedAtUtc: '2026-01-01T00:00:00Z', rowVersion: 1
      }))} />
  );
  return { grants, onGranted, onClose };
}

const resultRow = (name: string) => {
  const list = screen.getByRole('list', { name: /Result for each employee/i });
  return within(within(list).getAllByRole('listitem').find((li) => li.textContent?.includes(name))!);
};

describe('Granting seats to several employees', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('sends one command per employee with its own idempotency key and reports each result', async () => {
    const { grants, onGranted, onClose } = setup((id) => granted(id));
    await pickAccount();
    for (const e of EMPLOYEES) await addEmployee(e.name);
    fireEvent.click(screen.getByRole('button', { name: 'Remove Luis Cruz' }));
    fireEvent.click(screen.getByRole('button', { name: 'Give access to 2 people' }));

    expect(await screen.findByRole('heading', { name: 'Results: 2 given access' })).toHaveFocus();
    expect(grants.map((g) => g.employeeId)).toEqual([EMPLOYEES[0].id, EMPLOYEES[1].id]);
    expect(new Set(grants.map((g) => g.key)).size).toBe(2);
    expect(onGranted).toHaveBeenCalledTimes(2);
    expect(onClose).not.toHaveBeenCalled();
    fireEvent.click(screen.getByRole('button', { name: 'Done' }));
    expect(onClose).toHaveBeenCalledOnce();
  });

  it('does not offer the same employee twice or one who already has a seat', async () => {
    setup((id) => granted(id), { assigned: [EMPLOYEES[1].id] });
    await pickAccount();
    await addEmployee('Carlo Mendoza');
    const added = await screen.findByRole('option', { name: /Carlo Mendoza.*Added/ });
    expect(added).toHaveAttribute('aria-disabled', 'true');
    expect(screen.getByRole('option', { name: /Ana Reyes.*Already assigned/ })).toHaveAttribute('aria-disabled', 'true');
    fireEvent.click(added);
    expect(within(screen.getByRole('list', { name: 'Employees to grant' })).getAllByRole('listitem')).toHaveLength(1);
  });

  it('offers probationary employees but not those on leave', async () => {
    const { grants } = setup((id) => granted(id), { statuses: ['Active', 'Probationary', 'OnLeave'] });
    await pickAccount();
    await addEmployee('Ana Reyes');
    expect(screen.getByRole('option', { name: /Luis Cruz/ })).toHaveAttribute('aria-disabled', 'true');
    fireEvent.click(screen.getByRole('button', { name: 'Give access' }));
    await waitFor(() => expect(grants.map((g) => g.employeeId)).toEqual([EMPLOYEES[1].id]));
  });

  it('keeps successful grants on partial failure and retries only the failed one with the same key', async () => {
    const [carlo, ana, luis] = EMPLOYEES;
    const { grants, onGranted } = setup((id, attempt) => {
      if (id === ana.id) return problem(409, 'ACCESS_ASSIGNMENT_ALREADY_ACTIVE', 'already holds');
      if (id === luis.id && attempt === 1) throw new TypeError('Failed to fetch');
      return granted(id);
    });
    await pickAccount();
    for (const e of EMPLOYEES) await addEmployee(e.name);
    fireEvent.click(screen.getByRole('button', { name: 'Give access to 3 people' }));

    await screen.findByRole('heading', { name: 'Results: 1 given access, 1 already had access, 1 not given access' });
    expect(resultRow(carlo.name).getByText('Access given')).toBeInTheDocument();
    expect(resultRow(ana.name).getByText('Already has access')).toBeInTheDocument();
    expect(resultRow(luis.name).getByText(/connection dropped/i)).toBeInTheDocument();

    fireEvent.click(screen.getByRole('button', { name: 'Try again for 1' }));
    await screen.findByRole('heading', { name: 'Results: 2 given access, 1 already had access' });
    const luisCalls = grants.filter((g) => g.employeeId === luis.id);
    expect(grants).toHaveLength(4);
    expect(luisCalls[0].key).toBe(luisCalls[1].key);
    expect(onGranted).toHaveBeenCalledTimes(2);
  });

  it('shows the server reason when one employee is refused', async () => {
    const { onClose } = setup(() => problem(422, 'EMPLOYEE_NOT_ELIGIBLE_FOR_ACCESS', 'Employee cannot receive access.'));
    await pickAccount();
    await addEmployee('Ana Reyes');
    fireEvent.click(screen.getByRole('button', { name: 'Give access' }));
    expect(await screen.findByText('Employee cannot receive access.')).toBeInTheDocument();
    expect(screen.getByText('corr-EMPLOYEE_NOT_ELIGIBLE_FOR_ACCESS')).toBeInTheDocument();
    expect(onClose).not.toHaveBeenCalled();
  });

  it('reports a seat that was granted but could not be notified', async () => {
    setup((id) => granted(id), {
      release: (url) => url.includes(EMPLOYEES[0].id)
        ? json({ releaseId: 'r1', portalPath: '/access/credential-releases/r1' }, 201)
        : problem(422, 'SERVICE_ACCOUNT_NO_VAULT_REFERENCE', 'No vault reference.')
    });
    await pickAccount();
    await addEmployee('Carlo Mendoza');
    await addEmployee('Ana Reyes');
    fireEvent.click(screen.getByRole('checkbox', { name: /Google Chat/i }));
    fireEvent.click(screen.getByRole('button', { name: 'Give access to 2 people' }));
    await screen.findByRole('heading', { name: 'Results: 2 given access' });
    expect(resultRow('Carlo Mendoza').getByText(/on its way/i)).toBeInTheDocument();
    expect(resultRow('Ana Reyes').getByText('Access given, link not sent')).toBeInTheDocument();
  });

  it('requires an employee and warns when an individual login would be shared', async () => {
    const { grants } = setup((id) => granted(id), { shared: false });
    await pickAccount();
    fireEvent.click(await screen.findByRole('button', { name: 'Give access' }));
    expect(await screen.findByText('Add at least one active employee from the list.')).toBeInTheDocument();
    expect(grants).toHaveLength(0);
    await addEmployee('Carlo Mendoza');
    expect(screen.queryByText(/registered as individual/i)).not.toBeInTheDocument();
    await addEmployee('Ana Reyes');
    await waitFor(() => expect(screen.getByText(/registered as individual, but 2 people/i)).toBeInTheDocument());
  });
});
