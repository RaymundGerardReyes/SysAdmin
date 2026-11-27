# STRIDE Threat Model Registry

| ID | Category | Threat | Mitigation | Verification |
| --- | --- | --- | --- | --- |
| T-01 | Spoofing | Forged Cloudflare/Google identity headers | `CloudflareAccessJwtValidator` + server-side `GoogleAuthEndpoints` OIDC verification + fail-closed `middleware.ts` | `google-login-and-redirect.unit.test.tsx` |
| T-02 | Tampering | Mutating committed payment or audit rows | PostgreSQL role `eduquest_app` denied `UPDATE/DELETE/TRUNCATE` (`SQLSTATE 42501`); compensating `VoidEntry` | `PostgresTestFixture` live grant check |
| T-03 | Repudiation | Untracked admin edits or silent restores | Transactional `AuditEvent` + mandatory `auditReason` + non-destructive `SafeRestore` new version | `SafeFieldRestoreWizard` |
| T-04 | Information Disclosure | Search returning unauthorized or hidden records | Authorization-first SQL + `DocumentSectionVisibility` pushdown + secret redaction | `PostgresRankedSearchService.cs` |
| T-05 | Elevation of Privilege | Offboarded user retaining active session or seat | Immediate `SessionRevocation` + `EmployeeOffboardingAccessFlagHandler` + `LoginRegistry` fail-closed sync | `ApplicationUserTable` |
