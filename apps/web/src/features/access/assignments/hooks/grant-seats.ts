import { ApiClientError } from '@/lib/api/browser-client';
import type { ServiceAccountDto } from '@/features/access/accounts/api/service-accounts.client';
import type { EmployeeListItemDto } from '@/features/core/employees/api/employees.client';
import { grantEmployeeAccess } from '../api/assignments.client';
import type { GrantedAssignmentPayload } from '../components/grant-access-modal';
import { tryIssueOptionalCredentialRelease } from './grant-access-form.helpers';

export type SeatOutcomeKind = 'granted' | 'notice-queued' | 'notice-failed' | 'already-assigned' | 'failed';

export interface SeatOutcome {
  readonly employee: EmployeeListItemDto;
  readonly kind: SeatOutcomeKind;
  readonly detail?: string;
  readonly correlationId?: string;
}

export interface GrantSeatsArgs {
  readonly account: ServiceAccountDto;
  readonly employees: ReadonlyArray<EmployeeListItemDto>;
  readonly accessRole: string;
  /** Set only when the admin asked for a Google Chat notice and the account is eligible. */
  readonly noticeTtlMinutes: string | null;
  readonly alreadyAssignedIds: ReadonlySet<string>;
  /** The same employee, account and role must get the same key until it succeeds, so retries are safe. */
  readonly idempotencyKeyFor: (employeeId: string) => string;
  readonly onGranted: (assignment: GrantedAssignmentPayload) => void;
  readonly onProgress: (done: number) => void;
}

/**
 * Sends one GrantEmployeeAccess command per employee, in order. Each keeps its own authorization
 * check, idempotency key and audit event, and one refusal never undoes or blocks the others.
 */
export async function grantSeats(args: GrantSeatsArgs): Promise<ReadonlyArray<SeatOutcome>> {
  const outcomes: SeatOutcome[] = [];
  for (const employee of args.employees) {
    outcomes.push(
      args.alreadyAssignedIds.has(employee.id)
        ? { employee, kind: 'already-assigned' }
        : await grantOneSeat(employee, args)
    );
    args.onProgress(outcomes.length);
  }
  return outcomes;
}

async function grantOneSeat(employee: EmployeeListItemDto, args: GrantSeatsArgs): Promise<SeatOutcome> {
  const { account } = args;
  try {
    const res = await grantEmployeeAccess(
      { serviceAccountId: account.id, employeeId: employee.id, accessRole: args.accessRole },
      args.idempotencyKeyFor(employee.id)
    );
    const release =
      args.noticeTtlMinutes !== null
        ? await tryIssueOptionalCredentialRelease(res.assignmentId, args.noticeTtlMinutes)
        : null;

    args.onGranted({
      assignmentId: res.assignmentId,
      serviceId: res.serviceId,
      serviceAccountId: res.serviceAccountId,
      employeeId: res.employeeId,
      accessRole: res.accessRole,
      status: res.status,
      rowVersion: Number(res.rowVersion ?? 1),
      accountIdentifier: account.accountIdentifier,
      isSharedAccount: account.isSharedAccount,
      employeeBusinessId: employee.businessId,
      employeeFullName: employee.derivedFullName,
      credentialReleaseId: release?.releaseId,
      credentialReleasePortalPath: release?.portalPath
    });

    if (!release) return { employee, kind: 'granted' };
    if (!release.warning) return { employee, kind: 'notice-queued' };
    return {
      employee,
      kind: 'notice-failed',
      detail: release.warning.summary,
      correlationId: release.warning.correlationId
    };
  } catch (err) {
    if (!(err instanceof ApiClientError)) {
      return {
        employee,
        kind: 'failed',
        detail: 'The connection dropped before the server answered. Trying again will not create a duplicate seat.'
      };
    }
    const { errorCode, summary, correlationId } = err.translated;
    return errorCode === 'ACCESS_ASSIGNMENT_ALREADY_ACTIVE'
      ? { employee, kind: 'already-assigned' }
      : { employee, kind: 'failed', detail: summary, correlationId };
  }
}

/** Keeps earlier results and replaces only the employees that were tried again. */
export function mergeOutcomes(
  previous: ReadonlyArray<SeatOutcome>,
  next: ReadonlyArray<SeatOutcome>
): ReadonlyArray<SeatOutcome> {
  const retried = new Map(next.map((o) => [o.employee.id, o]));
  return previous.map((o) => retried.get(o.employee.id) ?? o);
}
