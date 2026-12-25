import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { Employee360Header } from '@/features/core/employees/components/employee-360-header';
import { Employee360EntitlementsTab } from '@/features/core/employees/components/employee-360-entitlements-tab';

describe('Employee 360 Profile integration', () => {
  it('renders identity linkage and pending-offboarding entitlements banner', () => {
    render(
      <div>
        <Employee360Header
          profile={{
            id: 'emp-360-1',
            businessId: 'EMP-204',
            firstName: 'Elena',
            middleName: null,
            lastName: 'Cruz',
            suffix: null,
            derivedFullName: 'Elena Cruz',
            workEmail: 'elena.cruz@eduquest.internal',
            departmentId: 'dept-1',
            departmentBusinessId: 'DEPT-OPS',
            departmentName: 'Operations',
            isDepartmentHead: true,
            jobTitle: 'Director of Operations',
            status: 'Offboarded',
            startDate: '2024-02-01',
            endDate: '2026-11-25',
            duplicateReviewStatus: 'Clear',
            potentialDuplicateOfEmployeeId: null,
            rowVersion: 3,
            linkedIdentityAccount: {
              applicationUserId: 'usr-204',
              userBusinessId: 'USR-204',
              normalizedEmail: 'elena.cruz@eduquest.internal',
              userStatus: 'Disabled',
              registryDesiredStatus: 'Disabled',
              employmentStanding: 'Offboarded',
              hasGoogleIdentityBound: true,
              activeSessionCount: 0
            }
          }}
        />
        <Employee360EntitlementsTab
          entitlements={{
            activeAssignmentCount: 0,
            pendingOffboardingCount: 1,
            assignments: [
              {
                assignmentId: 'asg-99',
                serviceId: 'svc-gh',
                serviceBusinessId: 'SVC-GITHUB',
                serviceName: 'GitHub Enterprise',
                serviceAccountId: 'sa-gh',
                accountIdentifier: 'eduquest-shared-bot',
                isSharedAccount: true,
                externalAccountStatus: 'Active',
                accessRole: 'Maintainer',
                status: 'PendingOffboarding',
                grantedAtUtc: '2025-01-10T00:00:00Z',
                rowVersion: 2
              }
            ]
          }}
        />
      </div>
    );

    expect(screen.getByRole('heading', { name: 'Elena Cruz' })).toBeInTheDocument();
    expect(screen.getByText(/1 Seat\(s\) Flagged Pending Offboarding/i)).toBeInTheDocument();
    expect(screen.getByText('Provider Account: Active')).toBeInTheDocument();
    expect(screen.getByText('Employee Seat: PendingOffboarding')).toBeInTheDocument();
  });
});
