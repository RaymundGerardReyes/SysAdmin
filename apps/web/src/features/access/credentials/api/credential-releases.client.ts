import { browserApiFetch } from '@/lib/api/browser-client';
import type { ApiSchema } from '@/types/openapi.generated';

export type CredentialReleaseStatusDto = ApiSchema<'CredentialReleaseStatusDto'>;
export type CredentialReleaseIssuedDto = ApiSchema<'CredentialReleaseIssuedDto'>;
export type CredentialReleaseRedeemedResponse = ApiSchema<'CredentialReleaseRedeemedResponse'>;
export type CredentialReleaseRevokedDto = ApiSchema<'CredentialReleaseRevokedDto'>;
export type IssueCredentialReleaseRequest = ApiSchema<'IssueCredentialReleaseRequest'>;
export type RevokeCredentialReleaseRequest = ApiSchema<'RevokeCredentialReleaseRequest'>;
export type UpsertEmployeeChatIdentityRequest = ApiSchema<'UpsertEmployeeChatIdentityRequest'>;
export type EmployeeChatIdentityDto = ApiSchema<'EmployeeChatIdentityDto'>;

export function listAssignmentCredentialReleases(assignmentId: string) {
  return browserApiFetch<ReadonlyArray<CredentialReleaseStatusDto>>(
    `/api/v1/access/assignments/${encodeURIComponent(assignmentId)}/credential-releases`
  );
}

export function issueCredentialRelease(
  assignmentId: string,
  payload: IssueCredentialReleaseRequest = {}
) {
  return browserApiFetch<CredentialReleaseIssuedDto>(
    `/api/v1/access/assignments/${encodeURIComponent(assignmentId)}/credential-releases`,
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'cred-issue'
    }
  );
}

export function getCredentialReleaseStatus(releaseId: string) {
  return browserApiFetch<CredentialReleaseStatusDto>(
    `/api/v1/access/credential-releases/${encodeURIComponent(releaseId)}`
  );
}

export function redeemCredentialRelease(releaseId: string) {
  return browserApiFetch<CredentialReleaseRedeemedResponse>(
    `/api/v1/access/credential-releases/${encodeURIComponent(releaseId)}/redeem`,
    {
      method: 'POST',
      idempotencyPrefix: 'cred-redeem'
    }
  );
}

export function revokeCredentialRelease(
  releaseId: string,
  payload: RevokeCredentialReleaseRequest
) {
  return browserApiFetch<CredentialReleaseRevokedDto>(
    `/api/v1/access/credential-releases/${encodeURIComponent(releaseId)}/revoke`,
    {
      method: 'POST',
      body: payload,
      idempotencyPrefix: 'cred-revoke'
    }
  );
}

export function upsertEmployeeChatIdentity(
  employeeId: string,
  payload: UpsertEmployeeChatIdentityRequest
) {
  return browserApiFetch<EmployeeChatIdentityDto>(
    `/api/v1/notifications/chat-identities/${encodeURIComponent(employeeId)}`,
    {
      method: 'PUT',
      body: payload,
      idempotencyPrefix: 'chat-id-link'
    }
  );
}
