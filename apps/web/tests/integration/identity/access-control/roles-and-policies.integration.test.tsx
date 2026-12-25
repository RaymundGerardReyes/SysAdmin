import { fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { RolesPermissionsManager } from '@/features/identity/access-control/components/roles-permissions-manager';
import { ResourcePolicyTable } from '@/features/identity/access-control/components/resource-policy-table';

describe('Identity RBAC Roles & ABAC Resource Policies integration', () => {
  afterEach(() => {
    vi.restoreAllMocks();
  });

  it('updates role permissions with expectedRowVersion, auditReason, and Idempotency-Key', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
      const url = String(input);
      if (url.includes('/api/v1/identity/roles/role-1/permissions') && init?.method === 'PUT') {
        return new Response(
          JSON.stringify({ roleId: 'role-1', permissionCodes: ['Identity.ListUsers'], rowVersion: 2 }),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      if (url.endsWith('/api/v1/identity/roles')) {
        return new Response(
          JSON.stringify([
            {
              id: 'role-1',
              code: 'AUDITOR',
              name: 'Auditor',
              description: 'Read-only auditor',
              rowVersion: 2,
              permissionCodes: ['Identity.ListUsers']
            }
          ]),
          { status: 200, headers: { 'Content-Type': 'application/json' } }
        );
      }
      return new Response('{}', { status: 404 });
    });

    render(
      <RolesPermissionsManager
        initialRoles={[
          {
            id: 'role-1',
            code: 'AUDITOR',
            name: 'Auditor',
            description: 'Read-only auditor',
            rowVersion: 1,
            permissionCodes: []
          }
        ]}
        permissions={[
          { id: 'perm-1', code: 'Identity.ListUsers', module: 'Identity', description: 'List users' }
        ]}
      />
    );

    fireEvent.click(screen.getByRole('button', { name: /edit permissions for auditor/i }));
    fireEvent.click(screen.getByRole('checkbox'));
    fireEvent.change(screen.getByLabelText(/^audit reason/i), {
      target: { value: 'Grant read access for quarterly audit' }
    });
    fireEvent.click(screen.getByRole('button', { name: /save permissions/i }));

    await waitFor(() => {
      const putCall = fetchMock.mock.calls.find(
        ([u, init]) => String(u).includes('/roles/role-1/permissions') && init?.method === 'PUT'
      );
      expect(putCall).toBeTruthy();
      const headers = new Headers(putCall?.[1]?.headers);
      expect(headers.get('Idempotency-Key')).toMatch(/^role-perms-/);
      const body = JSON.parse(String(putCall?.[1]?.body));
      expect(body).toMatchObject({
        permissionIds: ['perm-1'],
        expectedRowVersion: 1,
        auditReason: 'Grant read access for quarterly audit'
      });
    });
  });

  it('deletes an ABAC resource policy with mandatory auditReason query param', async () => {
    const fetchMock = vi.spyOn(globalThis, 'fetch').mockImplementation(async (input, init) => {
      const url = String(input);
      if (url.includes('/api/v1/identity/resource-policies/pol-1') && init?.method === 'DELETE') {
        return new Response(null, { status: 204 });
      }
      if (url.endsWith('/api/v1/identity/resource-policies')) {
        return new Response(JSON.stringify({ items: [], nextCursor: null, hasMore: false }), {
          status: 200,
          headers: { 'Content-Type': 'application/json' }
        });
      }
      return new Response('{}', { status: 404 });
    });

    render(
      <ResourcePolicyTable
        initialPolicies={[
          {
            id: 'pol-1',
            applicationUserId: 'usr-1',
            operationCode: 'Billing.RecordPayment',
            resourceType: 'Subscription',
            resourceIdPattern: '*',
            effect: 'Deny',
            rowVersion: 1,
            createdAtUtc: '2026-12-01T00:00:00Z'
          }
        ]}
        users={[
          {
            id: 'usr-1',
            businessId: 'USR-0001',
            email: 'finance@eduquest.internal',
            displayName: 'Finance User',
            status: 'Active',
            registryDesiredStatus: 'Enabled',
            employmentStanding: 'Active',
            linkedEmployeeId: null,
            hasGoogleIdentity: true,
            rowVersion: 1
          }
        ]}
      />
    );

    fireEvent.click(screen.getByRole('button', { name: /delete policy billing\.recordpayment/i }));
    fireEvent.change(screen.getByLabelText(/deletion audit reason/i), {
      target: { value: 'Temporary freeze lifted after finance review' }
    });
    fireEvent.click(screen.getByRole('button', { name: /confirm delete/i }));

    await waitFor(() => {
      const delCall = fetchMock.mock.calls.find(
        ([u, init]) => String(u).includes('/resource-policies/pol-1?auditReason=') && init?.method === 'DELETE'
      );
      expect(delCall).toBeTruthy();
    });
  });
});
