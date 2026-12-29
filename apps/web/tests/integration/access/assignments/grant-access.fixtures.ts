import { fireEvent, screen } from '@testing-library/react';

export const SVC = '22222222-2222-4222-8222-222222222222';
export const ACCOUNT = '11111111-1111-4111-8111-111111111111';
export const EMPLOYEES = [
  { id: '33333333-3333-4333-8333-333333333331', businessId: 'EMP-101', name: 'Carlo Mendoza' },
  { id: '33333333-3333-4333-8333-333333333332', businessId: 'EMP-102', name: 'Ana Reyes' },
  { id: '33333333-3333-4333-8333-333333333333', businessId: 'EMP-103', name: 'Luis Cruz' }
];

export const json = (body: unknown, status = 200) =>
  new Response(JSON.stringify(body), { status, headers: { 'content-type': 'application/json' } });

export const problem = (status: number, errorCode: string, detail: string) =>
  json({ status, errorCode, detail, correlationId: `corr-${errorCode}` }, status);

export function account(overrides: Record<string, unknown> = {}) {
  return {
    id: ACCOUNT, serviceId: SVC, serviceBusinessId: 'SVC-001', serviceName: 'Canva',
    accountIdentifier: 'design@canva.internal', displayLabel: 'Canva Shared', isSharedAccount: true,
    hasStoredPassword: true, passwordUpdatedAtUtc: '2026-12-01T00:00:00Z', externalStatus: 'Active', verificationStatus: 'Verified',
    verifiedAtUtc: null, activeAssignmentCount: 0, rowVersion: 1, ...overrides
  };
}

export const employeesPage = {
  items: EMPLOYEES.map((e) => ({
    id: e.id, businessId: e.businessId, derivedFullName: e.name, workEmail: `${e.businessId}@eduquest.internal`,
    departmentId: 'd', departmentName: 'Design', jobTitle: 'Designer', status: 'Active',
    duplicateReviewStatus: 'Clear', rowVersion: 1
  })),
  nextCursor: null,
  hasMore: false
};

export const granted = (employeeId: string) =>
  json({ assignmentId: `asg-${employeeId}`, serviceId: SVC, serviceAccountId: ACCOUNT, employeeId,
    accessRole: 'Member', status: 'Active', rowVersion: 1 }, 201);

export async function pickAccount() {
  const input = await screen.findByRole('combobox', { name: /^Login/i });
  fireEvent.focus(input);
  fireEvent.click(await screen.findByRole('option', { name: /Canva Shared/i }));
}

export async function addEmployee(name: string) {
  const input = screen.getByRole('combobox', { name: /^Employees/i });
  fireEvent.focus(input);
  fireEvent.change(input, { target: { value: `@${name}` } });
  fireEvent.click(await screen.findByRole('option', { name: new RegExp(name) }));
}
