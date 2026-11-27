export type EduQuestRole = 'Admin' | 'SecurityAdmin' | 'GovernanceAdmin' | 'HRAdmin' | 'ITOps' | 'Finance' | 'Auditor' | 'Staff';

export interface AuthenticatedSessionContext {
  readonly actorId: string;
  readonly email: string;
  readonly displayName: string;
  readonly sessionId: string;
  readonly roles: ReadonlyArray<string>;
  readonly permissions: ReadonlyArray<string>;
  readonly isAuthenticated: boolean;
}
